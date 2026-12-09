using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>Orders follow the stock: staff at a location see and send only what that location supplies.</summary>
public class OrderLocationTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private const string Password = "Passw0rd!Passw0rd";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static string Tag() => Guid.NewGuid().ToString("N")[..10];
    private static async Task<T> Read<T>(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<T>(Json))!;

    private async Task<T> WithAsync<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <summary>As the admin does it: the services know who is calling.</summary>
    private async Task<T> AsAsync<TService, T>(Guid who, Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<StaffCaller>().UserId = who;
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private async Task<Guid> PlaceAsync() => (await WithAsync<IStockLocationService, StockLocationDto>(s =>
        s.CreateAsync(new StockLocationInput { Code = "O" + Tag(), Name = "Place " + Tag() }))).Id;

    private async Task<string> RoleAsync(params string[] permissions) =>
        (await WithAsync<IStaffAdminService, StaffRoleDto>(s => s.SaveRoleAsync(new StaffRoleInput("Role " + Tag(), permissions)))).Name;

    private async Task<(Guid Id, string Email)> PersonAsync(IReadOnlyList<string>? businessRoles = null, StaffPlacementInput? at = null)
    {
        var email = $"o-{Tag()}@example.test";
        var created = await WithAsync<IStaffAdminService, StaffUserDto>(s => s.CreateStaffAsync(new StaffUserInput(email, null, Password, businessRoles, at)));
        return (created.Id, email);
    }

    private Task SupplyAsync(params Guid[] locations) =>
        WithAsync<IOnlineSupplyService, OnlineSupplyDto>(s => s.SaveAsync(new OnlineSupplyInput(locations, PriorityAllocationRule.RuleKey)));

    private async Task<ProductDto> ProductAsync(HttpClient c, Guid location, int quantity)
    {
        var p = await Read<ProductDto>(await c.PostAsJsonAsync("/api/v1/products", new ProductInput { Name = "Loc " + Tag(), Sku = "LOC-" + Tag(), Price = 10m }));
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/products/{p.Id}/listing", new ProductListingInput { Published = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync($"/api/v1/products/{p.Id}/stock/adjustments",
            new StockAdjustmentInput { Delta = quantity, Reason = "Delivery", LocationId = location })).StatusCode);
        return p;
    }

    private static async Task<BasketDto> BasketAsync(HttpClient c, params ProductDto[] products)
    {
        var basket = await Read<BasketDto>(await c.PostAsJsonAsync("/api/v1/baskets", new BasketCreateInput()));
        foreach (var product in products)
            Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/baskets/{basket.Id}/lines/{product.Id}", new BasketLineInput { Quantity = 1 })).StatusCode);
        return basket;
    }

    private static CheckoutInput Details() => new()
    {
        Email = $"loc-{Tag()}@example.com",
        ShippingAddress = new AddressInput { Recipient = "Ada Buyer", Line1 = "1 High St", City = "Leeds", PostalCode = "LS1 1AA", CountryCode = "GB" },
    };

    private static async Task<OrderDto> OrderAsync(HttpClient c, params ProductDto[] products)
    {
        var basket = await BasketAsync(c, products);
        var r = await c.PostAsJsonAsync($"/api/v1/baskets/{basket.Id}/checkout", Details());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await Read<OrderDto>(r);
    }

    private static Task<HttpResponseMessage> StageAsync(HttpClient c, OrderDto o, OrderStage to) =>
        c.PostAsJsonAsync($"/api/v1/orders/{o.Id}/stage", new OrderStageInput { Stage = to }, Json);

    private sealed record Shops(Guid Norwich, Guid Cambridge, HttpClient Admin, ProductDto Apple, ProductDto Pear,
        OrderDto Split, OrderDto NorwichOnly, OrderDto CambridgeOnly,
        (Guid Id, string Email) NorwichPacker, (Guid Id, string Email) CambridgePacker, (Guid Id, string Email) NorwichViewer, (Guid Id, string Email) Head);

    // Apple is held at Norwich, pear at Cambridge, so an order for both has to be split. Staff: a packer at each, a viewer at Norwich, a head office person.
    private async Task<Shops> ShopsAsync()
    {
        var admin = await factory.CreateAuthenticatedApiClientAsync();
        var (norwich, cambridge) = (await PlaceAsync(), await PlaceAsync());
        await SupplyAsync(norwich, cambridge);
        var apple = await ProductAsync(admin, norwich, 20);
        var pear = await ProductAsync(admin, cambridge, 20);
        var split = await OrderAsync(admin, apple, pear);
        var norwichOnly = await OrderAsync(admin, apple);
        var cambridgeOnly = await OrderAsync(admin, pear);

        var packer = await RoleAsync(Permissions.OrdersFulfil);
        var viewer = await RoleAsync(Permissions.OrdersView);
        var head = await RoleAsync(Permissions.OrdersFulfil, Permissions.OrdersRefund);
        return new(norwich, cambridge, admin, apple, pear, split, norwichOnly, cambridgeOnly,
            await PersonAsync(at: new(norwich, [packer])), await PersonAsync(at: new(cambridge, [packer])), await PersonAsync(at: new(norwich, [viewer])),
            await PersonAsync([head]));
    }

    private Task<List<Guid>> VisibleAsync(Guid who) => AsAsync<IOrderService, List<Guid>>(who, async s => (await s.ListAsync(1, 100, null, null)).Items.Select(o => o.Id).ToList());

    [Fact]
    public async Task Staff_at_a_location_see_only_the_orders_it_supplies()
    {
        var s = await ShopsAsync();

        var norwich = await VisibleAsync(s.NorwichPacker.Id);
        Assert.Contains(s.Split.Id, norwich);
        Assert.Contains(s.NorwichOnly.Id, norwich);
        Assert.DoesNotContain(s.CambridgeOnly.Id, norwich);
        var cambridge = await VisibleAsync(s.CambridgePacker.Id);
        Assert.Contains(s.Split.Id, cambridge);
        Assert.Contains(s.CambridgeOnly.Id, cambridge);
        Assert.DoesNotContain(s.NorwichOnly.Id, cambridge);
        Assert.Contains(s.NorwichOnly.Id, await VisibleAsync(s.NorwichViewer.Id));

        // Whole-business staff, and the shop itself, see everything.
        var all = await VisibleAsync(s.Head.Id);
        Assert.Contains(s.CambridgeOnly.Id, all);
        Assert.Contains(s.NorwichOnly.Id, all);
        Assert.Contains(s.CambridgeOnly.Id, (await WithAsync<IOrderService, List<Guid>>(async x => (await x.ListAsync(1, 100, null, null)).Items.Select(o => o.Id).ToList())));
    }

    [Fact]
    public async Task An_order_outside_the_area_looks_like_one_that_does_not_exist_everywhere_it_can_be_asked_for()
    {
        var s = await ShopsAsync();
        var other = s.CambridgeOnly;
        var who = s.NorwichPacker.Id;

        Assert.Null(await AsAsync<IOrderService, OrderDto?>(who, x => x.GetAsync(other.Id)));
        Assert.Null(await AsAsync<IOrderService, OrderDto?>(who, x => x.GetByNumberAsync(other.Number)));
        Assert.Null(await AsAsync<IFulfilmentService, object?>(who, x => x.ListShipmentsAsync(other.Id).ContinueWith(t => (object?)t.Result)));
        Assert.Null(await AsAsync<IFulfilmentService, object?>(who, x => x.ListAllocationsAsync(other.Id).ContinueWith(t => (object?)t.Result)));
        Assert.Null(await AsAsync<IFulfilmentService, object?>(who, x => x.ListReturnsAsync(other.Id).ContinueWith(t => (object?)t.Result)));
        Assert.Null(await AsAsync<IFulfilmentService, AllocationChoicesDto?>(who, x => x.GetAllocationChoicesAsync(other.Id)));
        Assert.Null(await AsAsync<IPaymentService, object?>(who, x => x.ListAsync(other.Id).ContinueWith(t => (object?)t.Result)));
        Assert.Null(await AsAsync<IOrderService, OrderDto?>(who, x => x.ChangeStageAsync(other.Id, OrderStage.Processing)));
        Assert.Null(await AsAsync<IFulfilmentService, ShipmentDto?>(who, x => x.ShipAsync(other.Id, new ShipmentInput())));

        Assert.NotNull(await AsAsync<IOrderService, OrderDto?>(who, x => x.GetAsync(s.Split.Id)));
        Assert.NotNull(await AsAsync<IOrderService, OrderDto?>(s.Head.Id, x => x.GetAsync(other.Id)));
    }

    [Fact]
    public async Task A_split_order_is_sent_one_locations_items_at_a_time_and_completes_when_the_last_goes()
    {
        var s = await ShopsAsync();
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(s.Admin, s.Split, OrderStage.Processing)).StatusCode);

        // Naming the other location, or sending what is not theirs, is refused.
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() =>
            AsAsync<IFulfilmentService, ShipmentDto?>(s.NorwichPacker.Id, x => x.ShipAsync(s.Split.Id, new ShipmentInput { LocationId = s.Cambridge })));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() =>
            AsAsync<IFulfilmentService, ShipmentDto?>(s.NorwichViewer.Id, x => x.ShipAsync(s.Split.Id, new ShipmentInput())));

        // "Everything" for them is just their own location's items; the order stays open.
        var parcel = (await AsAsync<IFulfilmentService, ShipmentDto?>(s.NorwichPacker.Id, x => x.ShipAsync(s.Split.Id, new ShipmentInput())))!;
        Assert.Equal(s.Norwich, parcel.LocationId);
        Assert.Equal(OrderStage.Processing, (await s.Admin.GetFromJsonAsync<OrderDto>("/api/v1/orders/" + s.Split.Id, Json))!.Stage);
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() =>
            AsAsync<IFulfilmentService, ShipmentDto?>(s.NorwichPacker.Id, x => x.ShipAsync(s.Split.Id, new ShipmentInput()))); // nothing of theirs is left

        var rest = (await AsAsync<IFulfilmentService, ShipmentDto?>(s.CambridgePacker.Id, x => x.ShipAsync(s.Split.Id, new ShipmentInput())))!;
        Assert.Equal(s.Cambridge, rest.LocationId);
        Assert.Equal(OrderStage.Completed, (await s.Admin.GetFromJsonAsync<OrderDto>("/api/v1/orders/" + s.Split.Id, Json))!.Stage);
    }

    [Fact]
    public async Task Goods_come_back_only_through_a_location_that_sent_them()
    {
        var s = await ShopsAsync();
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(s.Admin, s.Split, OrderStage.Processing)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await s.Admin.PostAsJsonAsync($"/api/v1/orders/{s.Split.Id}/shipments", new ShipmentInput(), Json)).StatusCode);
        var applesLine = s.Split.Lines.First(l => l.ProductId == s.Apple.Id).Id;
        ReturnInput Back() => new() { Reason = "Not wanted", Lines = [new ReturnLineInput { OrderLineId = applesLine, Quantity = 1 }] };

        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IFulfilmentService, ReturnDto?>(s.CambridgePacker.Id, x => x.RecordReturnAsync(s.Split.Id, Back())));
        Assert.NotNull(await AsAsync<IFulfilmentService, ReturnDto?>(s.NorwichPacker.Id, x => x.RecordReturnAsync(s.Split.Id, Back())));
    }

    [Fact]
    public async Task Moving_an_orders_stock_needs_the_right_at_both_locations()
    {
        var s = await ShopsAsync();
        var line = s.NorwichOnly.Lines[0].Id;
        // The pear is held at Cambridge only, so give the Norwich packer an apple to move across: stock for it at Cambridge too.
        Assert.Equal(HttpStatusCode.OK, (await s.Admin.PostAsJsonAsync($"/api/v1/products/{s.Apple.Id}/stock/adjustments",
            new StockAdjustmentInput { Delta = 5, Reason = "Delivery", LocationId = s.Cambridge })).StatusCode);
        var moveToCambridge = new AllocationDecisionInput { Shares = [new AllocationShareInput { OrderLineId = line, LocationId = s.Cambridge, Quantity = 1 }] };

        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IFulfilmentService, AllocationChoicesDto?>(s.NorwichPacker.Id, x => x.DecideAllocationAsync(s.NorwichOnly.Id, moveToCambridge)));
        Assert.False((await AsAsync<IFulfilmentService, AllocationChoicesDto?>(s.NorwichPacker.Id, x => x.GetAllocationChoicesAsync(s.NorwichOnly.Id)))!.CanDecide);
        Assert.True((await AsAsync<IFulfilmentService, AllocationChoicesDto?>(s.Head.Id, x => x.GetAllocationChoicesAsync(s.NorwichOnly.Id)))!.CanDecide);
        Assert.NotNull(await AsAsync<IFulfilmentService, AllocationChoicesDto?>(s.Head.Id, x => x.DecideAllocationAsync(s.NorwichOnly.Id, moveToCambridge)));
    }

    [Fact]
    public async Task Confirming_a_waiting_order_needs_every_location_that_still_has_something_to_send()
    {
        var s = await ShopsAsync();
        await WithAsync<IOnlineSupplyService, OnlineSupplyDto>(x => x.SaveAsync(new OnlineSupplyInput([s.Norwich, s.Cambridge], StaffDecideAllocationRule.RuleKey)));
        var order = await OrderAsync(s.Admin, s.Apple, s.Pear); // waiting; Norwich and Cambridge both hold some

        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IFulfilmentService, AllocationChoicesDto?>(s.CambridgePacker.Id, x => x.DecideAllocationAsync(order.Id, new AllocationDecisionInput())));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IFulfilmentService, AllocationChoicesDto?>(s.CambridgePacker.Id, x => x.DecideAllocationAsync(order.Id,
            new AllocationDecisionInput { Shares = [new AllocationShareInput { OrderLineId = order.Lines.First(l => l.ProductId == s.Pear.Id).Id, LocationId = s.Cambridge, Quantity = 1 }] })));
        Assert.True((await AsAsync<IFulfilmentService, AllocationChoicesDto?>(s.Head.Id, x => x.DecideAllocationAsync(order.Id, new AllocationDecisionInput())))!.AwaitingDecision == false);
    }

    private async Task<ReturnRequestDto> AskAsync(Guid orderId, Guid lineId) =>
        (await WithAsync<IReturnRequestService, ReturnRequestDto?>(x => x.RequestAsync(orderId,
            new ReturnRequestInput { Reason = "Not wanted", Lines = [new ReturnRequestLineInput { OrderLineId = lineId, Quantity = 1 }] })))!;

    [Fact]
    public async Task Return_requests_are_answered_by_locations_only_when_the_shop_allows_it()
    {
        var s = await ShopsAsync();
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(s.Admin, s.Split, OrderStage.Processing)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await s.Admin.PostAsJsonAsync($"/api/v1/orders/{s.Split.Id}/shipments", new ShipmentInput(), Json)).StatusCode);
        var apple = await AskAsync(s.Split.Id, s.Split.Lines.First(l => l.ProductId == s.Apple.Id).Id);
        var pear = await AskAsync(s.Split.Id, s.Split.Lines.First(l => l.ProductId == s.Pear.Id).Id);
        var answer = new ReturnResponseInput();
        Task<ReturnRequestDto?> Approve(Guid who, Guid id) => AsAsync<IReturnRequestService, ReturnRequestDto?>(who, x => x.ApproveAsync(id, answer));

        // Off, as it starts: only whole-business staff, and a location sees none.
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => Approve(s.NorwichPacker.Id, apple.Id));
        Assert.Empty((await AsAsync<IReturnRequestService, Core.Paging.PagedResult<ReturnRequestDto>>(s.NorwichPacker.Id, x => x.ListAsync(null, 1, 50))).Items);
        Assert.Equal(0, await AsAsync<IReturnRequestService, int>(s.NorwichPacker.Id, x => x.WaitingCountAsync()));

        await WithAsync<IOnlineSupplyService, OnlineSupplyDto>(x => x.SaveAsync(new OnlineSupplyInput([s.Norwich, s.Cambridge], null, true)));
        Assert.Contains(apple.Id, (await AsAsync<IReturnRequestService, Core.Paging.PagedResult<ReturnRequestDto>>(s.NorwichPacker.Id, x => x.ListAsync(null, 1, 50))).Items.Select(r => r.Id));
        Assert.NotNull(await Approve(s.NorwichPacker.Id, apple.Id));                                                    // its own item
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => Approve(s.NorwichPacker.Id, pear.Id));        // Cambridge's item
        Assert.NotNull(await Approve(s.Head.Id, pear.Id));

        // A request on an order they do not supply is not theirs to see.
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(s.Admin, s.CambridgeOnly, OrderStage.Processing)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await s.Admin.PostAsJsonAsync($"/api/v1/orders/{s.CambridgeOnly.Id}/shipments", new ShipmentInput(), Json)).StatusCode);
        var other = await AskAsync(s.CambridgeOnly.Id, s.CambridgeOnly.Lines[0].Id);
        Assert.Null(await AsAsync<IReturnRequestService, ReturnRequestDto?>(s.NorwichPacker.Id, x => x.GetAsync(other.Id)));
    }

    [Fact]
    public async Task Cancelling_and_completing_a_whole_order_need_the_right_everywhere()
    {
        var s = await ShopsAsync();

        // Starting work on an order they supply is theirs to do.
        Assert.NotNull(await AsAsync<IOrderService, OrderDto?>(s.NorwichPacker.Id, x => x.ChangeStageAsync(s.Split.Id, OrderStage.Processing)));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IOrderService, OrderDto?>(s.NorwichPacker.Id, x => x.ChangeStageAsync(s.Split.Id, OrderStage.Cancelled)));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IOrderService, OrderDto?>(s.NorwichPacker.Id, x => x.ChangeStageAsync(s.Split.Id, OrderStage.Completed))); // Cambridge's items are unsent

        // On an order only their own location supplies, completing is fine; cancelling is still not.
        Assert.NotNull(await AsAsync<IOrderService, OrderDto?>(s.NorwichPacker.Id, x => x.ChangeStageAsync(s.NorwichOnly.Id, OrderStage.Processing)));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IOrderService, OrderDto?>(s.NorwichPacker.Id, x => x.ChangeStageAsync(s.NorwichOnly.Id, OrderStage.Cancelled)));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IOrderService, OrderDto?>(s.NorwichViewer.Id, x => x.ChangeStageAsync(s.NorwichOnly.Id, OrderStage.Completed)));
        Assert.NotNull(await AsAsync<IOrderService, OrderDto?>(s.NorwichPacker.Id, x => x.ChangeStageAsync(s.NorwichOnly.Id, OrderStage.Completed)));

        // Someone with the right everywhere can.
        Assert.NotNull(await AsAsync<IOrderService, OrderDto?>(s.Head.Id, x => x.ChangeStageAsync(s.Split.Id, OrderStage.Cancelled)));
    }

    [Fact]
    public async Task Money_and_the_wider_business_are_for_those_who_hold_the_right_everywhere()
    {
        var s = await ShopsAsync();
        var packer = await factory.CreateAuthenticatedApiClientAsync(s.NorwichPacker.Email, Password);
        var head = await factory.CreateAuthenticatedApiClientAsync(s.Head.Email, Password);
        var payment = new PaymentInput { Provider = "manual", Amount = 1m };

        // The orders themselves they may open.
        Assert.Equal(HttpStatusCode.OK, (await packer.GetAsync("/api/v1/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await packer.GetAsync($"/api/v1/orders/{s.NorwichOnly.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await packer.GetAsync($"/api/v1/orders/{s.CambridgeOnly.Id}")).StatusCode);

        var basket = await BasketAsync(s.Admin, s.Apple);
        foreach (var path in new[] { $"/api/v1/baskets/{basket.Id}", "/api/v1/vouchers", "/api/v1/disputes", "/api/v1/unreconciled-payments", "/api/v1/payment-providers" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await packer.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await head.GetAsync(path)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await packer.PostAsJsonAsync($"/api/v1/orders/{s.NorwichOnly.Id}/payments", payment, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await packer.PostAsJsonAsync($"/api/v1/orders/{s.NorwichOnly.Id}/refunds", payment, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await packer.PostAsJsonAsync($"/api/v1/orders/{s.NorwichOnly.Id}/payments/start", new StartPaymentInput { Provider = "manual" }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await head.PostAsJsonAsync($"/api/v1/orders/{s.NorwichOnly.Id}/payments", payment, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await head.PostAsJsonAsync($"/api/v1/orders/{s.NorwichOnly.Id}/refunds", payment, Json)).StatusCode);
    }

    [Fact]
    public async Task Someone_who_fulfils_for_some_locations_but_views_everywhere_sees_all_and_sends_only_their_own()
    {
        var s = await ShopsAsync();
        var viewAll = await RoleAsync(Permissions.OrdersView);
        var packer = await RoleAsync(Permissions.OrdersFulfil);
        var person = await PersonAsync([viewAll], new(s.Norwich, [packer]));

        Assert.Contains(s.CambridgeOnly.Id, await VisibleAsync(person.Id));
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(s.Admin, s.NorwichOnly, OrderStage.Processing)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(s.Admin, s.CambridgeOnly, OrderStage.Processing)).StatusCode);
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IFulfilmentService, ShipmentDto?>(person.Id, x => x.ShipAsync(s.CambridgeOnly.Id, new ShipmentInput())));
        Assert.NotNull(await AsAsync<IFulfilmentService, ShipmentDto?>(person.Id, x => x.ShipAsync(s.NorwichOnly.Id, new ShipmentInput())));
    }

    [Fact]
    public async Task Orders_with_no_stock_recorded_belong_to_where_online_orders_took_stock_before()
    {
        var s = await ShopsAsync();
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<PiranhaCommerceDbContext>().Set<OrderAllocation>().Where(a => a.OrderId == s.NorwichOnly.Id).ExecuteDeleteAsync();

        // Nothing says Norwich supplied it, and the older default is the top location, which the packer does not work at.
        Assert.DoesNotContain(s.NorwichOnly.Id, await VisibleAsync(s.NorwichPacker.Id));
        Assert.Contains(s.NorwichOnly.Id, await VisibleAsync(s.Head.Id));
    }

    [Fact]
    public async Task Placing_an_order_still_answers_whatever_the_placer_supplies()
    {
        var s = await ShopsAsync();
        var till = await RoleAsync(Permissions.OrdersCreate);
        var person = await PersonAsync(at: new(s.Norwich, [till]));
        var basket = await BasketAsync(s.Admin, s.Pear); // Cambridge supplies it

        var placed = await AsAsync<IOrderService, OrderDto?>(person.Id, x => x.CheckoutAsync(basket.Id, Details()));

        Assert.NotNull(placed);
        Assert.Null(await AsAsync<IOrderService, OrderDto?>(person.Id, x => x.GetAsync(placed!.Id))); // and yet it is not theirs to open
        Assert.NotNull(await WithAsync<IOrderService, OrderDto?>(x => x.GetAsync(placed!.Id)));       // the shop itself (storefront, expiry) is never limited
    }

    [Fact]
    public async Task The_waiting_count_covers_only_what_the_person_can_see()
    {
        var s = await ShopsAsync();
        await WithAsync<IOnlineSupplyService, OnlineSupplyDto>(x => x.SaveAsync(new OnlineSupplyInput([s.Norwich, s.Cambridge], StaffDecideAllocationRule.RuleKey)));
        Task<int> CountAsync(Guid who) => AsAsync<IFulfilmentService, int>(who, x => x.AwaitingAllocationCountAsync());
        var (norwichBefore, cambridgeBefore, headBefore) = (await CountAsync(s.NorwichPacker.Id), await CountAsync(s.CambridgePacker.Id), await CountAsync(s.Head.Id));

        var order = await OrderAsync(s.Admin, s.Apple); // set aside at Norwich, waiting for a decision

        Assert.Equal(norwichBefore + 1, await CountAsync(s.NorwichPacker.Id));
        Assert.Equal(cambridgeBefore, await CountAsync(s.CambridgePacker.Id));
        Assert.Equal(headBefore + 1, await CountAsync(s.Head.Id));
        Assert.NotNull(order);
    }

    [Fact]
    public void The_new_permissions_are_per_location_and_the_wider_ones_are_not_assignable()
    {
        var catalog = factory.Services.GetRequiredService<PermissionCatalog>();
        Assert.True(catalog.Find(Permissions.OrdersView)!.PerLocation);
        Assert.True(catalog.Find(Permissions.OrdersFulfil)!.PerLocation);
        Assert.False(catalog.Find(Permissions.OrdersRefund)!.PerLocation);
        Assert.Null(catalog.Find(Permissions.OrdersViewEverywhere));
        Assert.Null(catalog.Find(Permissions.OrdersFulfilEverywhere));
        Assert.Null(catalog.Find(Permissions.OrdersRefundEverywhere));
    }
}
