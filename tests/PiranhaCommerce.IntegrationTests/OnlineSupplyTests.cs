using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>Several locations supplying online orders: how an order is shared between them, sent from them and put back.</summary>
public class OnlineSupplyTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static string Tag() => Guid.NewGuid().ToString("N")[..10];
    private static async Task<T> Read<T>(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<T>(Json))!;

    private async Task<T> WithAsync<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private async Task<Guid> PlaceAsync() => (await WithAsync<IStockLocationService, StockLocationDto>(s =>
        s.CreateAsync(new StockLocationInput { Code = "S" + Tag(), Name = "Place " + Tag() }))).Id;

    private Task<OnlineSupplyDto> SupplyAsync(params Guid[] locations) =>
        WithAsync<IOnlineSupplyService, OnlineSupplyDto>(s => s.SaveAsync(new OnlineSupplyInput(locations, PriorityAllocationRule.RuleKey)));

    private Task<OnlineSupplyDto> StaffDecideAsync(params Guid[] locations) =>
        WithAsync<IOnlineSupplyService, OnlineSupplyDto>(s => s.SaveAsync(new OnlineSupplyInput(locations, StaffDecideAllocationRule.RuleKey)));

    private static Task<HttpResponseMessage> DecideAsync(HttpClient c, OrderDto o, params (Guid Location, int Quantity)[] shares) =>
        c.PutAsJsonAsync($"/api/v1/orders/{o.Id}/allocations", new AllocationDecisionInput
        {
            Shares = shares.Length == 0 ? null : shares.Select(s => new AllocationShareInput { OrderLineId = o.Lines[0].Id, LocationId = s.Location, Quantity = s.Quantity }).ToList(),
        }, Json);

    private static async Task<AllocationChoicesDto> ChoicesAsync(HttpClient c, OrderDto o) => await Read<AllocationChoicesDto>(await c.GetAsync($"/api/v1/orders/{o.Id}/allocations/choices"));

    private async Task<ProductDto> ProductAsync(HttpClient c, params (Guid Location, int Quantity)[] stock)
    {
        var p = await Read<ProductDto>(await c.PostAsJsonAsync("/api/v1/products", new ProductInput { Name = "Sup " + Tag(), Sku = "SUP-" + Tag(), Price = 10m }));
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/products/{p.Id}/listing", new ProductListingInput { Published = true })).StatusCode);
        foreach (var (location, quantity) in stock)
            Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync($"/api/v1/products/{p.Id}/stock/adjustments",
                new StockAdjustmentInput { Delta = quantity, Reason = "Delivery", LocationId = location })).StatusCode);
        return p;
    }

    private static async Task<decimal> StockAsync(HttpClient c, ProductDto p, Guid location) =>
        (await c.GetFromJsonAsync<StockLevelDto>($"/api/v1/products/{p.Id}/stock"))!.Locations.Where(l => l.LocationId == location).Sum(l => l.Quantity);

    private static async Task<HttpResponseMessage> CheckoutAsync(HttpClient c, params (ProductDto Product, int Quantity)[] lines)
    {
        var basket = await Read<BasketDto>(await c.PostAsJsonAsync("/api/v1/baskets", new BasketCreateInput()));
        foreach (var (product, quantity) in lines)
            Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/baskets/{basket.Id}/lines/{product.Id}", new BasketLineInput { Quantity = quantity })).StatusCode);
        return await c.PostAsJsonAsync($"/api/v1/baskets/{basket.Id}/checkout", new CheckoutInput
        {
            Email = $"sup-{Tag()}@example.com",
            ShippingAddress = new AddressInput { Recipient = "Ada Buyer", Line1 = "1 High St", City = "Leeds", PostalCode = "LS1 1AA", CountryCode = "GB" },
        });
    }

    private static async Task<OrderDto> OrderAsync(HttpClient c, params (ProductDto Product, int Quantity)[] lines)
    {
        var r = await CheckoutAsync(c, lines);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await Read<OrderDto>(r);
    }

    private static async Task<List<AllocationDto>> AllocationsAsync(HttpClient c, OrderDto o) =>
        await Read<List<AllocationDto>>(await c.GetAsync($"/api/v1/orders/{o.Id}/allocations"));

    private static async Task<List<ShipmentDto>> ShipmentsAsync(HttpClient c, OrderDto o) =>
        await Read<List<ShipmentDto>>(await c.GetAsync($"/api/v1/orders/{o.Id}/shipments"));

    private static async Task<OrderDto> GetAsync(HttpClient c, OrderDto o) => await Read<OrderDto>(await c.GetAsync($"/api/v1/orders/{o.Id}"));
    private static Task<HttpResponseMessage> StageAsync(HttpClient c, OrderDto o, OrderStage to) => c.PostAsJsonAsync($"/api/v1/orders/{o.Id}/stage", new OrderStageInput { Stage = to }, Json);
    private static Task<HttpResponseMessage> ShipAsync(HttpClient c, OrderDto o, ShipmentInput input) => c.PostAsJsonAsync($"/api/v1/orders/{o.Id}/shipments", input, Json);

    private static Dictionary<Guid, int> PerPlace(IEnumerable<AllocationDto> rows) => rows.GroupBy(r => r.LocationId).ToDictionary(g => g.Key, g => g.Sum(r => r.Quantity));

    // ---- sharing an order out ------------------------------------------------------------------------------------------------

    [Fact]
    public async Task The_whole_order_comes_from_the_first_location_that_has_it_all()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, second) = (await PlaceAsync(), await PlaceAsync());
        await SupplyAsync(first, second);
        var apple = await ProductAsync(staff, (first, 5), (second, 5));
        var pear = await ProductAsync(staff, (second, 5));

        var simple = await OrderAsync(staff, (apple, 2));
        var needsSecond = await OrderAsync(staff, (apple, 1), (pear, 1)); // only the second has both: one parcel, not two

        Assert.Equal(new() { [first] = 2 }, PerPlace(await AllocationsAsync(staff, simple)));
        Assert.Equal(new() { [second] = 2 }, PerPlace(await AllocationsAsync(staff, needsSecond)));
        Assert.Equal(3, await StockAsync(staff, apple, first));
        Assert.Equal(4, await StockAsync(staff, apple, second));
    }

    [Fact]
    public async Task An_order_no_one_location_can_fill_is_split_even_within_a_line()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, second, third) = (await PlaceAsync(), await PlaceAsync(), await PlaceAsync());
        await SupplyAsync(first, second, third);
        var apple = await ProductAsync(staff, (first, 3), (second, 2), (third, 4));

        var order = await OrderAsync(staff, (apple, 7)); // first + third is the highest-ranked pair with seven

        Assert.Equal(new() { [first] = 3, [third] = 4 }, PerPlace(await AllocationsAsync(staff, order)));
        Assert.Equal(2, await StockAsync(staff, apple, second));
    }

    [Fact]
    public async Task Not_enough_between_them_is_refused_and_nothing_is_taken_and_other_locations_do_not_count()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, second, notSupplying) = (await PlaceAsync(), await PlaceAsync(), await PlaceAsync());
        await SupplyAsync(first, second);
        var apple = await ProductAsync(staff, (first, 1), (second, 1), (notSupplying, 50));

        var r = await CheckoutAsync(staff, (apple, 3));

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("Not enough stock", await r.Content.ReadAsStringAsync());
        Assert.Equal(1, await StockAsync(staff, apple, first));
        Assert.Equal(1, await StockAsync(staff, apple, second));
    }

    [Fact]
    public async Task Two_buyers_after_the_last_of_something_at_two_locations_both_get_one_and_a_third_does_not()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, second) = (await PlaceAsync(), await PlaceAsync());
        await SupplyAsync(first, second);
        var apple = await ProductAsync(staff, (first, 1), (second, 1));

        var results = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => CheckoutAsync(staff, (apple, 1))));

        Assert.Equal(2, results.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, await StockAsync(staff, apple, first));
        Assert.Equal(0, await StockAsync(staff, apple, second));
    }

    [Fact]
    public void A_rule_that_gives_the_wrong_amount_or_the_wrong_place_is_refused()
    {
        var (line, product, here) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var request = new AllocationRequest(new AddressInput(), [new(line, product, 2)], [new(here, new Dictionary<Guid, int> { [product] = 2 })]);

        void Refused(params AllocationShare[] shares) => Assert.Throws<InvalidOperationException>(() => OnlineSupplyCheck(request, shares));

        Refused(new AllocationShare(line, here, 1));
        Refused(new AllocationShare(line, here, 3));
        Refused(new AllocationShare(line, Guid.NewGuid(), 2));
        Refused(new AllocationShare(Guid.NewGuid(), here, 2));
        Refused(new AllocationShare(line, here, 3), new AllocationShare(line, here, -1));
        OnlineSupplyCheck(request, [new(line, here, 2)]);
    }

    private static void OnlineSupplyCheck(AllocationRequest request, IReadOnlyList<AllocationShare> shares)
    {
        var check = typeof(IOnlineSupplyService).Assembly.GetType("PiranhaCommerce.Ecommerce.OnlineSupply", throwOnError: true)!.GetMethod("Check")!;
        try { check.Invoke(null, [request, shares, "test"]); }
        catch (System.Reflection.TargetInvocationException ex) { throw ex.InnerException!; }
    }

    // ---- sending, cancelling, returning --------------------------------------------------------------------------------------

    private async Task<(HttpClient Staff, Guid First, Guid Second, ProductDto Product, OrderDto Order)> SplitOrderAsync()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, second) = (await PlaceAsync(), await PlaceAsync());
        await SupplyAsync(first, second);
        var apple = await ProductAsync(staff, (first, 3), (second, 2));
        var order = await OrderAsync(staff, (apple, 5));
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(staff, order, OrderStage.Processing)).StatusCode);
        return (staff, first, second, apple, await GetAsync(staff, order));
    }

    [Fact]
    public async Task A_split_order_is_sent_location_by_location()
    {
        var (staff, first, second, _, order) = await SplitOrderAsync();
        var line = order.Lines[0].Id;
        FulfilmentLineInput[] Of(int quantity) => [new() { OrderLineId = line, Quantity = quantity }];

        var unsaid = await ShipAsync(staff, order, new ShipmentInput { Lines = [.. Of(1)] });
        var tooMany = await ShipAsync(staff, order, new ShipmentInput { Lines = [.. Of(3)], LocationId = second });
        var one = await ShipAsync(staff, order, new ShipmentInput { LocationId = second });

        Assert.Equal(HttpStatusCode.BadRequest, unsaid.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, tooMany.StatusCode);
        Assert.Equal(HttpStatusCode.Created, one.StatusCode);
        Assert.Equal(2, Assert.Single((await Read<ShipmentDto>(one)).Lines).Quantity);
        Assert.Equal(OrderStage.Processing, (await GetAsync(staff, order)).Stage);

        // Three left, all of them at the first location: no need to say where from.
        Assert.Equal(HttpStatusCode.Created, (await ShipAsync(staff, order, new ShipmentInput { Lines = [.. Of(3)] })).StatusCode);
        Assert.Equal(OrderStage.Completed, (await GetAsync(staff, order)).Stage);
        Assert.Equal(new Guid?[] { second, first }, (await ShipmentsAsync(staff, order)).Select(s => s.LocationId));
        Assert.All(await AllocationsAsync(staff, order), a => Assert.Equal(a.Quantity, a.QuantityShipped));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sending_everything_makes_one_parcel_from_each_location(bool byMarkingItComplete)
    {
        var (staff, first, second, _, order) = await SplitOrderAsync();

        var r = byMarkingItComplete ? await StageAsync(staff, order, OrderStage.Completed) : await ShipAsync(staff, order, new ShipmentInput { TrackingNumber = "X1" });

        Assert.True(r.IsSuccessStatusCode);
        var parcels = await ShipmentsAsync(staff, order);
        Assert.Equal(new Dictionary<Guid, int> { [first] = 3, [second] = 2 }, parcels.ToDictionary(p => p.LocationId!.Value, p => p.Lines.Sum(l => l.Quantity)));
        Assert.Equal(OrderStage.Completed, (await GetAsync(staff, order)).Stage);
    }

    [Fact]
    public async Task Cancelling_puts_each_part_back_where_it_came_from()
    {
        var (staff, first, second, apple, order) = await SplitOrderAsync();

        Assert.Equal(HttpStatusCode.OK, (await StageAsync(staff, order, OrderStage.Cancelled)).StatusCode);

        Assert.Equal(3, await StockAsync(staff, apple, first));
        Assert.Equal(2, await StockAsync(staff, apple, second));
    }

    [Fact]
    public async Task Returns_go_back_where_they_were_sent_from_unless_told_otherwise()
    {
        var (staff, first, second, apple, order) = await SplitOrderAsync();
        Assert.Equal(HttpStatusCode.Created, (await ShipAsync(staff, order, new ShipmentInput())).StatusCode);
        Task<HttpResponseMessage> Back(int quantity, Guid? to = null) => staff.PostAsJsonAsync($"/api/v1/orders/{order.Id}/returns",
            new ReturnInput { Reason = "Not wanted", LocationId = to, Lines = [new ReturnLineInput { OrderLineId = order.Lines[0].Id, Quantity = quantity }] }, Json);

        Assert.Equal(HttpStatusCode.Created, (await Back(4)).StatusCode);
        var afterFour = (await StockAsync(staff, apple, first), await StockAsync(staff, apple, second));
        var elsewhere = await PlaceAsync();
        Assert.Equal(HttpStatusCode.Created, (await Back(1, elsewhere)).StatusCode);

        Assert.Equal(4, afterFour.Item1 + afterFour.Item2);
        Assert.True(afterFour.Item1 <= 3 && afterFour.Item2 <= 2); // neither gets back more than it sent
        Assert.Equal(1, await StockAsync(staff, apple, elsewhere));
    }

    [Fact]
    public async Task An_order_from_before_allocations_were_kept_goes_back_where_the_ledger_says()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (old, now) = (await PlaceAsync(), await PlaceAsync());
        await SupplyAsync(old);
        var apple = await ProductAsync(staff, (old, 5));
        var order = await OrderAsync(staff, (apple, 2));
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<PiranhaCommerceDbContext>().Set<OrderAllocation>().Where(a => a.OrderId == order.Id).ExecuteDeleteAsync();
        await SupplyAsync(now);

        Assert.Equal(old, Assert.Single(await AllocationsAsync(staff, order)).LocationId);
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(staff, order, OrderStage.Cancelled)).StatusCode);

        Assert.Equal(5, await StockAsync(staff, apple, old));
        Assert.Equal(0, await StockAsync(staff, apple, now));
    }

    [Fact]
    public async Task Putting_returns_somewhere_else_needs_stock_rights_there()
    {
        var (staff, _, _, apple, order) = await SplitOrderAsync();
        Assert.Equal(HttpStatusCode.Created, (await ShipAsync(staff, order, new ShipmentInput())).StatusCode);
        var (email, password) = await factory.CreateStaffAsync(Permissions.OrdersFulfil);
        var packer = await factory.CreateAuthenticatedApiClientAsync(email, password);
        var elsewhere = await PlaceAsync();
        Task<HttpResponseMessage> Back(Guid? to) => packer.PostAsJsonAsync($"/api/v1/orders/{order.Id}/returns",
            new ReturnInput { Reason = "Not wanted", LocationId = to, Lines = [new ReturnLineInput { OrderLineId = order.Lines[0].Id, Quantity = 1 }] }, Json);

        Assert.Equal(HttpStatusCode.Forbidden, (await Back(elsewhere)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Back(null)).StatusCode);
        Assert.Equal(0, await StockAsync(staff, apple, elsewhere));
    }

    [Fact]
    public async Task An_older_open_order_still_keeps_its_location_open_after_the_list_changes()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (old, now) = (await PlaceAsync(), await PlaceAsync());
        await SupplyAsync(old);
        var apple = await ProductAsync(staff, (old, 1));
        var order = await OrderAsync(staff, (apple, 1));
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<PiranhaCommerceDbContext>().Set<OrderAllocation>().Where(a => a.OrderId == order.Id).ExecuteDeleteAsync();

        await SupplyAsync(now);

        var error = await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => WithAsync<IStockLocationService, StockLocationDto?>(async s =>
        {
            var l = (await s.GetAsync(old))!;
            return await s.UpdateAsync(old, new StockLocationInput { Code = l.Code, Name = l.Name, Active = false });
        }));
        Assert.Contains("waiting to be sent", string.Join(" ", error.Errors.SelectMany(e => e.Value)));
    }

    // ---- staff deciding, and moving ------------------------------------------------------------------------------------------

    [Fact]
    public async Task Under_staff_decide_stock_is_set_aside_but_nothing_is_sent_until_it_is_confirmed()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, second) = (await PlaceAsync(), await PlaceAsync());
        await StaffDecideAsync(first, second);
        var apple = await ProductAsync(staff, (first, 5), (second, 5));
        var order = await OrderAsync(staff, (apple, 2));
        Assert.Equal(3, await StockAsync(staff, apple, first));
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(staff, order, OrderStage.Processing)).StatusCode);

        Assert.True((await ChoicesAsync(staff, order)).AwaitingDecision);
        Assert.DoesNotContain(OrderStage.Completed, (await GetAsync(staff, order)).NextStages);
        Assert.Equal(HttpStatusCode.Conflict, (await ShipAsync(staff, order, new ShipmentInput())).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await StageAsync(staff, order, OrderStage.Completed)).StatusCode);
        var listed = await WithAsync<IOrderService, bool>(async s => (await s.ListAsync(1, 100, null, order.Email)).Items.Single().AwaitingAllocation);
        Assert.True(listed);
        var waiting = await Read<PagedResult<OrderSummaryDto>>(await staff.GetAsync("/api/v1/orders?awaitingAllocation=true&pageSize=100"));
        Assert.Contains(waiting.Items, o => o.Id == order.Id);
        Assert.All(waiting.Items, o => Assert.True(o.AwaitingAllocation));

        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(staff, order)).StatusCode);

        Assert.False((await ChoicesAsync(staff, order)).AwaitingDecision);
        Assert.Equal(3, await StockAsync(staff, apple, first));
        Assert.Equal(HttpStatusCode.Created, (await ShipAsync(staff, order, new ShipmentInput())).StatusCode);
    }

    [Fact]
    public async Task Moving_puts_stock_back_on_one_shelf_and_takes_it_off_the_other()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, second, other) = (await PlaceAsync(), await PlaceAsync(), await PlaceAsync());
        await StaffDecideAsync(first, second);
        var apple = await ProductAsync(staff, (first, 3), (second, 2), (other, 9));
        var order = await OrderAsync(staff, (apple, 3));

        Assert.Equal(HttpStatusCode.Conflict, (await DecideAsync(staff, order, (second, 3))).StatusCode); // only two there
        Assert.Equal(HttpStatusCode.Conflict, (await DecideAsync(staff, order, (first, 1), (second, 1))).StatusCode); // does not add up
        Assert.Equal(HttpStatusCode.BadRequest, (await DecideAsync(staff, order, (other, 3))).StatusCode); // does not supply online orders
        Assert.True((await ChoicesAsync(staff, order)).AwaitingDecision);
        Assert.Equal((0m, 2m), (await StockAsync(staff, apple, first), await StockAsync(staff, apple, second)));

        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(staff, order, (first, 1), (second, 2))).StatusCode);

        Assert.Equal((2m, 0m), (await StockAsync(staff, apple, first), await StockAsync(staff, apple, second)));
        Assert.Equal(new() { [first] = 1, [second] = 2 }, PerPlace(await AllocationsAsync(staff, order)));
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(staff, order, OrderStage.Cancelled)).StatusCode);
        Assert.Equal((3m, 2m), (await StockAsync(staff, apple, first), await StockAsync(staff, apple, second)));
        Assert.Equal(HttpStatusCode.Conflict, (await DecideAsync(staff, order)).StatusCode);
    }

    [Fact]
    public async Task Only_what_has_not_been_sent_can_be_moved()
    {
        var (staff, first, second, apple, order) = await SplitOrderAsync(); // three from the first, two from the second
        Assert.Equal(HttpStatusCode.Created, (await ShipAsync(staff, order, new ShipmentInput { LocationId = second })).StatusCode);
        await ProductStockAsync(staff, apple, second, 3);

        Assert.Equal(HttpStatusCode.Conflict, (await DecideAsync(staff, order, (second, 5))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(staff, order, (second, 3))).StatusCode);

        var rows = await AllocationsAsync(staff, order);
        Assert.Equal((second, 5, 2), (Assert.Single(rows).LocationId, rows[0].Quantity, rows[0].QuantityShipped));
        Assert.Equal((3m, 0m), (await StockAsync(staff, apple, first), await StockAsync(staff, apple, second)));
    }

    private static async Task ProductStockAsync(HttpClient c, ProductDto p, Guid location, int add) =>
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync($"/api/v1/products/{p.Id}/stock/adjustments", new StockAdjustmentInput { Delta = add, Reason = "Delivery", LocationId = location })).StatusCode);

    // ---- the shop and the settings -------------------------------------------------------------------------------------------

    [Fact]
    public async Task The_shop_offers_what_the_supplying_locations_hold_between_them()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, second, other) = (await PlaceAsync(), await PlaceAsync(), await PlaceAsync());
        await SupplyAsync(first, second);
        var both = await ProductAsync(staff, (first, 1), (second, 2), (other, 40));
        var secondOnly = await ProductAsync(staff, (second, 1));
        var elsewhereOnly = await ProductAsync(staff, (other, 9));
        Task<ShopProductDto?> Shown(ProductDto p) => WithAsync<IShopCatalogueService, ShopProductDto?>(s => s.GetAsync(p.Id, null));

        Assert.Equal((true, (int?)3), ((await Shown(both))!.Available, (await Shown(both))!.Left));
        Assert.True((await Shown(secondOnly))!.Available);
        Assert.False((await Shown(elsewhereOnly))!.Available);
    }

    [Fact]
    public async Task A_location_in_use_cannot_be_closed_and_there_is_always_one_supplying()
    {
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, second) = (await PlaceAsync(), await PlaceAsync());
        var grouping = (await WithAsync<IStockLocationService, StockLocationDto>(s =>
            s.CreateAsync(new StockLocationInput { Code = "G" + Tag(), Name = "Region", HoldsStock = false }))).Id;
        await SupplyAsync(first, second);
        var apple = await ProductAsync(staff, (second, 1));
        var order = await OrderAsync(staff, (apple, 1));
        Task<StockLocationDto?> Close(Guid id) => WithAsync<IStockLocationService, StockLocationDto?>(async s =>
        {
            var l = (await s.GetAsync(id))!;
            return await s.UpdateAsync(id, new StockLocationInput { Code = l.Code, Name = l.Name, Active = false });
        });

        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => SupplyAsync());
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => SupplyAsync(grouping));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => Close(first));

        await SupplyAsync(first);
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => Close(second)); // an order is still waiting there
        Assert.Equal(HttpStatusCode.OK, (await StageAsync(staff, order, OrderStage.Cancelled)).StatusCode);
        await WithAsync<IStockService, bool>(async s => { await s.AdjustAsync(apple.Id, new StockAdjustmentInput { Delta = -1, Reason = "Moved", LocationId = second }); return true; });
        Assert.False((await Close(second))!.Active);
    }
}
