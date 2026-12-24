using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;
using PiranhaCommerce.Shipping.Manual;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>A shipping provider of one's own, plugged in beside the manual one, as a carrier package would be.</summary>
public class ShippingProviderTests(ShippingProviderTests.CarrierFactory factory) : IClassFixture<ShippingProviderTests.CarrierFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static string Tag() => Guid.NewGuid().ToString("N")[..8];
    private static async Task<T> Read<T>(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<T>(Json))!;

    /// <summary>What the test carrier saw.</summary>
    public sealed class CarrierProbe
    {
        public bool Fail { get; set; }
        public bool Slow { get; set; }
        public PiranhaCommerceDbContext? PreparedOn { get; set; }
        public PiranhaCommerceDbContext? PricedOn { get; set; }
        public bool? PricedInsideTransaction { get; set; }
        public object? PreparedSeenByPrice { get; set; }
    }

    /// <summary>"Asks the carrier" in Prepare (2.00 plus 1.00 a kilogram) and answers from that in Price, as a live carrier should.</summary>
    private sealed class TestCarrier(PiranhaCommerceDbContext db, CarrierProbe probe) : IShippingRateProvider
    {
        public string Key => "test-carrier";
        public string Title => "Test carrier";

        public async Task<object?> PrepareAsync(ShippingParcel parcel, CancellationToken ct = default)
        {
            probe.PreparedOn = db;
            if (probe.Fail) throw new HttpRequestException("The carrier is down.");
            // A slow query on the provider's context that takes no notice of being told to stop.
            if (probe.Slow) await db.Database.ExecuteSqlRawAsync(
                db.Database.ProviderName!.Contains("SqlServer") ? "WAITFOR DELAY '00:00:03'" : "SELECT pg_sleep(3)", CancellationToken.None);
            return 2m + parcel.WeightGrams / 1000m;
        }

        public Task<decimal?> PriceAsync(ShippingRateRequest request, CancellationToken ct = default)
        {
            probe.PricedInsideTransaction = db.Database.CurrentTransaction is not null;
            probe.PricedOn = db;
            probe.PreparedSeenByPrice = request.Prepared;
            return Task.FromResult(request.Prepared as decimal?);
        }
    }

    public sealed class CarrierFactory : PiranhaCommerceFactory
    {
        public CarrierProbe Probe { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(s => { s.AddSingleton(Probe); s.AddShippingRateProvider<TestCarrier>(); });
        }
    }

    private async Task<(HttpClient C, ShippingMethodDto Method)> CarrierMethodAsync(decimal? freeOver = null)
    {
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var r = await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods", new ShippingMethodInput { Name = "Carrier " + Tag(), Provider = "test-carrier", FreeOver = freeOver });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (c, await Read<ShippingMethodDto>(r));
    }

    private static async Task<BasketDto> BasketOf(HttpClient c, decimal price, int grams, int quantity)
    {
        var p = await Read<ProductDto>(await c.PostAsJsonAsync("/api/v1/products", new ProductInput { Name = "C " + Tag(), Price = price }));
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/products/{p.Id}/listing", new ProductListingInput { Published = true, WeightGrams = grams })).StatusCode);
        await c.PostAsJsonAsync($"/api/v1/products/{p.Id}/stock/adjustments", new StockAdjustmentInput { Delta = 100, Reason = "Delivery" });
        var basket = await Read<BasketDto>(await c.PostAsJsonAsync("/api/v1/baskets", new BasketCreateInput()));
        await c.PutAsJsonAsync($"/api/v1/baskets/{basket.Id}/lines/{p.Id}", new BasketLineInput { Quantity = quantity });
        return basket;
    }

    private static CheckoutInput Checkout(Guid methodId) => new()
    {
        Email = $"carrier-{Tag()}@example.com", ShippingMethodId = methodId,
        ShippingAddress = new AddressInput { Line1 = "1 High St", City = "Leeds", CountryCode = "GB", PostalCode = "LS1 1UR" },
    };

    private static Task<HttpResponseMessage> Quote(HttpClient c, BasketDto b, Guid methodId) =>
        c.PostAsJsonAsync($"/api/v1/baskets/{b.Id}/quote", new QuoteInput { ShippingMethodId = methodId, CountryCode = "GB" });

    [Fact]
    public async Task A_carrier_is_asked_outside_the_transaction_and_prices_from_what_it_was_told()
    {
        factory.Probe.Fail = false;
        var (c, method) = await CarrierMethodAsync();
        var providers = await Read<List<ShippingProviderDto>>(await c.GetAsync("/api/v1/configuration/shipping-providers"));
        Assert.Contains(providers, p => p.Key == "manual");
        Assert.Contains(providers, p => p.Key == "test-carrier" && p.Title == "Test carrier");
        Assert.Equal("Test carrier", (await Read<List<ShippingMethodDto>>(await c.GetAsync("/api/v1/configuration/shipping-methods"))).Single(m => m.Id == method.Id).ProviderTitle);

        var basket = await BasketOf(c, 10m, 750, 2); // 1.5 kg: 2.00 + 1.50
        Assert.Equal(3.5m, (await Read<QuoteDto>(await Quote(c, basket, method.Id))).ShippingTotal);

        factory.Probe.PreparedOn = factory.Probe.PricedOn = null;
        factory.Probe.PricedInsideTransaction = null;
        var order = await Read<OrderDto>(await c.PostAsJsonAsync($"/api/v1/baskets/{basket.Id}/checkout", Checkout(method.Id)));
        Assert.Equal(3.5m, order.ShippingTotal);
        Assert.NotNull(factory.Probe.PreparedOn);
        Assert.NotSame(factory.Probe.PreparedOn, factory.Probe.PricedOn); // asked aside, on a context of its own
        Assert.True(factory.Probe.PricedInsideTransaction);    // then priced in the order's transaction ...
        Assert.Equal(3.5m, factory.Probe.PreparedSeenByPrice); // ... from what it had been told
    }

    [Fact]
    public async Task A_carrier_that_fails_is_not_offered_and_the_shops_free_over_applies_to_it()
    {
        var (c, method) = await CarrierMethodAsync(freeOver: 30m);
        var small = await BasketOf(c, 10m, 1000, 1);
        var big = await BasketOf(c, 10m, 1000, 3);
        try
        {
            factory.Probe.Fail = true;
            Assert.Equal(HttpStatusCode.BadRequest, (await Quote(c, small, method.Id)).StatusCode);
            Assert.DoesNotContain(await Read<List<ShippingOptionDto>>(await c.GetAsync($"/api/v1/baskets/{small.Id}/shipping-options?countryCode=GB")), o => o.Id == method.Id);
            Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"/api/v1/baskets/{small.Id}/checkout", Checkout(method.Id))).StatusCode);
            Assert.Equal(BasketStatus.Open, (await Read<BasketDto>(await c.GetAsync($"/api/v1/baskets/{small.Id}"))).Status);
        }
        finally { factory.Probe.Fail = false; }

        Assert.Equal(3m, (await Read<QuoteDto>(await Quote(c, small, method.Id))).ShippingTotal);
        Assert.Equal(0m, (await Read<QuoteDto>(await Quote(c, big, method.Id))).ShippingTotal); // 30.00 of goods reaches "free over"
    }

    [Fact]
    public async Task A_carrier_left_behind_for_being_slow_does_not_upset_what_comes_next()
    {
        factory.Probe.Fail = false;
        var (c, method) = await CarrierMethodAsync();
        var basket = await BasketOf(c, 10m, 1000, 1);
        using var impatient = factory.WithWebHostBuilder(b => b.UseSetting("PiranhaCommerce:Ecommerce:ShippingQuoteTimeoutSeconds", "1"));
        var shopper = impatient.CreateClient();
        var basketUrl = $"/api/v1/storefront/guest/baskets/{basket.Id}";
        factory.Probe.Slow = true;
        try
        {
            // The carrier is still busy with its query when the shop carries on with its own.
            var options = await shopper.GetAsync($"{basketUrl}/shipping-options?countryCode=GB");
            Assert.True(options.IsSuccessStatusCode, await options.Content.ReadAsStringAsync());
            Assert.DoesNotContain(await Read<List<ShippingOptionDto>>(options), o => o.Id == method.Id);

            var quote = await shopper.PostAsJsonAsync($"{basketUrl}/quote", new QuoteInput { ShippingMethodId = method.Id, CountryCode = "GB" });
            Assert.Equal(HttpStatusCode.BadRequest, quote.StatusCode);
            var order = await shopper.PostAsJsonAsync($"{basketUrl}/checkout", Checkout(method.Id));
            Assert.Equal(HttpStatusCode.BadRequest, order.StatusCode);
        }
        finally { factory.Probe.Slow = false; }
    }

    [Fact]
    public async Task A_method_names_an_installed_provider_and_one_whose_provider_has_gone_is_never_offered()
    {
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var unknown = await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods", new ShippingMethodInput { Name = "Nope", Provider = "no-such-carrier" });
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);

        // Manual rates cannot be set on a method another provider prices.
        var (_, carrier) = await CarrierMethodAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/v1/shipping-manual/methods/{carrier.Id}/rates",
            new ManualShippingRatesInput { Rates = [new() { CountryCode = "*", Price = 1m }] })).StatusCode);

        // A method left behind when its provider's package was removed.
        var gone = await Read<ShippingMethodDto>(await ShippingTest.PostMethodAsync(c, new ShippingMethodInput { Name = "Gone " + Tag() }, 2m));
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<PiranhaCommerceDbContext>().Set<ShippingMethod>().Where(m => m.Id == gone.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Provider, "removed-carrier"));
        var listed = (await Read<List<ShippingMethodDto>>(await c.GetAsync("/api/v1/configuration/shipping-methods"))).Single(m => m.Id == gone.Id);
        Assert.Null(listed.ProviderTitle);
        Assert.Equal("removed-carrier", listed.Provider);

        var basket = await BasketOf(c, 10m, 100, 1);
        Assert.DoesNotContain(await Read<List<ShippingOptionDto>>(await c.GetAsync($"/api/v1/baskets/{basket.Id}/shipping-options?countryCode=GB")), o => o.Id == gone.Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"/api/v1/baskets/{basket.Id}/checkout", Checkout(gone.Id))).StatusCode);

        // Editing it without naming a provider keeps the one it has.
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/configuration/shipping-methods/{carrier.Id}", new ShippingMethodInput { Name = "Renamed " + Tag() })).StatusCode);
        Assert.Equal("test-carrier", (await Read<List<ShippingMethodDto>>(await c.GetAsync("/api/v1/configuration/shipping-methods"))).Single(m => m.Id == carrier.Id).Provider);
    }
}
