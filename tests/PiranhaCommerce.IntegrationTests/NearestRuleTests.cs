using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>The rule that sends an order from the location nearest the buyer.</summary>
public class NearestRuleTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static string Tag() => Guid.NewGuid().ToString("N")[..10];
    private static async Task<T> Read<T>(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<T>(Json))!;

    // Made-up points on a line: the buyer sits next to NEAR; FAR is a long way off.
    private const string Near = "NR1 3QN", Far = "LS1 1AA", Buyer = "NR2 1AB", Elsewhere = "CB2 1TN", Unknown = "ZE1 0AA";

    private async Task<T> WithAsync<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private void Points()
    {
        factory.Postcodes.Throw = false;
        factory.Postcodes.Set(Near, 52.63, 1.29);
        factory.Postcodes.Set(Buyer, 52.62, 1.30);
        factory.Postcodes.Set(Elsewhere, 52.20, 0.12);
        factory.Postcodes.Set(Far, 53.80, -1.55);
    }

    private async Task<Guid> PlaceAsync(string? postcode) => (await WithAsync<IStockLocationService, StockLocationDto>(s =>
        s.CreateAsync(new StockLocationInput { Code = "N" + Tag(), Name = "Place " + Tag(), Postcode = postcode }))).Id;

    private Task SupplyAsync(string rule, params Guid[] locations) =>
        WithAsync<IOnlineSupplyService, OnlineSupplyDto>(s => s.SaveAsync(new OnlineSupplyInput(locations, rule)));

    private async Task<ProductDto> ProductAsync(HttpClient c, params (Guid Location, int Quantity)[] stock)
    {
        var p = await Read<ProductDto>(await c.PostAsJsonAsync("/api/v1/products", new ProductInput { Name = "Near " + Tag(), Sku = "NR-" + Tag(), Price = 10m }));
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/products/{p.Id}/listing", new ProductListingInput { Published = true })).StatusCode);
        foreach (var (location, quantity) in stock)
            Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync($"/api/v1/products/{p.Id}/stock/adjustments",
                new StockAdjustmentInput { Delta = quantity, Reason = "Delivery", LocationId = location })).StatusCode);
        return p;
    }

    private static async Task<OrderDto> OrderAsync(HttpClient c, string postcode, string country, params ProductDto[] products)
    {
        var basket = await Read<BasketDto>(await c.PostAsJsonAsync("/api/v1/baskets", new BasketCreateInput()));
        foreach (var p in products)
            Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/baskets/{basket.Id}/lines/{p.Id}", new BasketLineInput { Quantity = 1 })).StatusCode);
        var r = await c.PostAsJsonAsync($"/api/v1/baskets/{basket.Id}/checkout", new CheckoutInput
        {
            Email = $"near-{Tag()}@example.com",
            ShippingAddress = new AddressInput { Recipient = "Ada Buyer", Line1 = "1 High St", City = "Norwich", PostalCode = postcode, CountryCode = country },
        });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await Read<OrderDto>(r);
    }

    private static async Task<List<Guid>> FromAsync(HttpClient c, OrderDto o) =>
        (await Read<List<AllocationDto>>(await c.GetAsync($"/api/v1/orders/{o.Id}/allocations"))).Select(a => a.LocationId).Distinct().ToList();

    [Fact]
    public async Task The_location_nearest_the_buyer_sends_it_even_when_another_is_preferred()
    {
        Points();
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (far, near) = (await PlaceAsync(Far), await PlaceAsync(Near));
        await SupplyAsync(NearestAllocationRule.RuleKey, far, near); // far is listed first
        var apple = await ProductAsync(staff, (far, 5), (near, 5));

        Assert.Equal([near], await FromAsync(staff, await OrderAsync(staff, Buyer, "GB", apple)));
        Assert.Equal([far], await FromAsync(staff, await OrderAsync(staff, Far, "GB", apple)));
    }

    [Fact]
    public async Task Fewest_locations_still_beats_nearest()
    {
        Points();
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (nearA, nearB, far) = (await PlaceAsync(Near), await PlaceAsync(Elsewhere), await PlaceAsync(Far));
        await SupplyAsync(NearestAllocationRule.RuleKey, nearA, nearB, far);
        var apple = await ProductAsync(staff, (nearA, 5), (far, 5));
        var pear = await ProductAsync(staff, (nearB, 5), (far, 5));

        Assert.Equal([far], await FromAsync(staff, await OrderAsync(staff, Buyer, "GB", apple, pear))); // one parcel from far, not two from near
    }

    [Fact]
    public async Task A_location_with_no_postcode_comes_after_those_that_have_one()
    {
        Points();
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (unplaced, far) = (await PlaceAsync(null), await PlaceAsync(Far));
        await SupplyAsync(NearestAllocationRule.RuleKey, unplaced, far);
        var apple = await ProductAsync(staff, (unplaced, 5), (far, 5));

        Assert.Equal([far], await FromAsync(staff, await OrderAsync(staff, Buyer, "GB", apple)));
    }

    [Fact]
    public async Task Without_a_usable_destination_or_service_it_is_priority_order_and_checkout_still_works()
    {
        Points();
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, near) = (await PlaceAsync(Far), await PlaceAsync(Near));
        await SupplyAsync(NearestAllocationRule.RuleKey, first, near);
        var apple = await ProductAsync(staff, (first, 9), (near, 9));

        Assert.Equal([first], await FromAsync(staff, await OrderAsync(staff, Buyer, "IE", apple)));   // not in the UK
        Assert.Equal([first], await FromAsync(staff, await OrderAsync(staff, Unknown, "GB", apple)));  // a postcode nobody knows
        Assert.Equal([first], await FromAsync(staff, await OrderAsync(staff, "not a postcode", "GB", apple)));
        factory.Postcodes.Throw = true;
        try { Assert.Equal([first], await FromAsync(staff, await OrderAsync(staff, Buyer, "GB", apple))); }
        finally { factory.Postcodes.Throw = false; }
    }

    [Fact]
    public async Task Other_rules_never_ask_the_postcode_service()
    {
        Points();
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        var (first, near) = (await PlaceAsync(Far), await PlaceAsync(Near));
        var apple = await ProductAsync(staff, (first, 9), (near, 9));
        var before = factory.Postcodes.Calls;

        await SupplyAsync(PriorityAllocationRule.RuleKey, first, near);
        await OrderAsync(staff, Buyer, "GB", apple);
        await SupplyAsync(StaffDecideAllocationRule.RuleKey, first, near);
        await OrderAsync(staff, Buyer, "GB", apple);
        Assert.Equal(before, factory.Postcodes.Calls);

        await SupplyAsync(NearestAllocationRule.RuleKey, first, near);
        await OrderAsync(staff, Buyer, "GB", apple);
        Assert.True(factory.Postcodes.Calls > before);
    }

    [Fact]
    public async Task The_supply_page_says_which_postcodes_the_service_does_not_know()
    {
        Points();
        var (known, unknown, none) = (await PlaceAsync(Near), await PlaceAsync(Unknown), await PlaceAsync(null));
        await SupplyAsync(NearestAllocationRule.RuleKey, known, unknown, none);

        var supply = await WithAsync<IOnlineSupplyService, OnlineSupplyDto>(s => s.GetCheckedAsync());
        Assert.True(supply.Locations.Single(l => l.LocationId == known).PostcodeFound);
        Assert.False(supply.Locations.Single(l => l.LocationId == unknown).PostcodeFound);
        Assert.Null(supply.Locations.Single(l => l.LocationId == none).PostcodeFound);
    }

    [Fact]
    public async Task A_locations_postcode_is_tidied_checked_and_can_be_cleared()
    {
        var id = await PlaceAsync(" nr1  3qn ");
        Assert.Equal("NR1 3QN", (await WithAsync<IStockLocationService, StockLocationDto?>(s => s.GetAsync(id)))!.Postcode);

        var error = await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => PlaceAsync("hello"));
        Assert.Contains("UK postcode", string.Join(" ", error.Errors.SelectMany(e => e.Value)));

        StockLocationInput Same(string? postcode) => new() { Code = "X", Name = "Renamed", Postcode = postcode };
        await WithAsync<IStockLocationService, StockLocationDto?>(s => s.UpdateAsync(id, Same(null)));  // left out: unchanged
        Assert.Equal("NR1 3QN", (await WithAsync<IStockLocationService, StockLocationDto?>(s => s.GetAsync(id)))!.Postcode);
        await WithAsync<IStockLocationService, StockLocationDto?>(s => s.UpdateAsync(id, Same("")));    // empty: cleared
        Assert.Null((await WithAsync<IStockLocationService, StockLocationDto?>(s => s.GetAsync(id)))!.Postcode);
    }
}