using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>A tax provider of one's own in place of the manual one, as an outside tax service's package would be.</summary>
public class TaxProviderTests(TaxProviderTests.OwnTaxFactory factory) : IClassFixture<TaxProviderTests.OwnTaxFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static string Tag() => Guid.NewGuid().ToString("N")[..8];
    private static async Task<T> Read<T>(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<T>(Json))!;

    public enum Fault { None, Prepare, Calculate, BadFigures, PriceChanges, Slow, Database, SlowCalculation }

    public sealed class TaxProbe
    {
        public Fault Fault { get; set; }
        public PiranhaCommerceDbContext? PreparedOn { get; set; }
        public PiranhaCommerceDbContext? CalculatedOn { get; set; }
        public bool? CalculatedInsideTransaction { get; set; }
        public int Calculations { get; set; }
    }

    /// <summary>Charges 10% on goods and 5% on shipping, "asking its service" for the 10% in Prepare.</summary>
    private sealed class TestTax(PiranhaCommerceDbContext db, TaxProbe probe, IServiceScopeFactory scopes) : ITaxProvider
    {
        public string Key => "test-tax";
        public string Title => "Test tax";

        public async Task<object?> PrepareAsync(TaxRequest request, CancellationToken ct = default)
        {
            probe.PreparedOn = db;
            if (probe.Fault == Fault.Slow) await BusyAsync();
            if (probe.Fault == Fault.Prepare) throw new HttpRequestException("The tax service is down.");
            if (probe.Fault == Fault.PriceChanges)
            {
                await using var scope = scopes.CreateAsyncScope();
                var other = scope.ServiceProvider.GetRequiredService<PiranhaCommerceDbContext>();
                var ids = request.Lines.Select(l => l.ProductId).ToList();
                await other.Set<Product>().Where(p => ids.Contains(p.Id)).ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, p => p.Price + 1m), ct);
            }
            return 10m;
        }

        public async Task<TaxResult?> CalculateAsync(TaxRequest request, object? prepared, CancellationToken ct = default)
        {
            // A slow query that does stop when told to.
            if (probe.Fault == Fault.SlowCalculation) await db.Database.ExecuteSqlRawAsync(
                db.Database.ProviderName!.Contains("SqlServer") ? "WAITFOR DELAY '00:00:20'" : "SELECT pg_sleep(20)", ct);
            probe.CalculatedInsideTransaction = db.Database.CurrentTransaction is not null;
            probe.Calculations++;
            probe.CalculatedOn = db;
            if (probe.Fault == Fault.Calculate) throw new InvalidOperationException("No.");
            if (probe.Fault == Fault.Database) throw new InvalidOperationException("Query failed.", new LostConnection());
            var rate = (decimal)prepared!;
            var lines = request.Lines.Select(l => new TaxedAmount(l.Amount * rate / 100m, "Test tax", rate)).ToList();
            if (probe.Fault == Fault.BadFigures) lines.RemoveAt(0);
            return new TaxResult(lines, new TaxedAmount(request.ShippingAmount * 5m / 100m, "Carriage tax", 5m));
        }

        public async Task<IReadOnlyDictionary<Guid, decimal>> RatesAsync(string countryCode, IReadOnlyCollection<Guid> taxClassIds, CancellationToken ct = default)
        {
            if (probe.Fault == Fault.Prepare) throw new HttpRequestException("The tax service is down.");
            if (probe.Fault == Fault.Slow) await BusyAsync();
            return taxClassIds.ToDictionary(id => id, _ => 10m);
        }

        /// <summary>A slow query on the provider's context that takes no notice of being told to stop.</summary>
        private Task BusyAsync() => db.Database.ExecuteSqlRawAsync(
            db.Database.ProviderName!.Contains("SqlServer") ? "WAITFOR DELAY '00:00:03'" : "SELECT pg_sleep(3)", CancellationToken.None);
    }

    /// <summary>A carrier that has no price until the order is being placed, so the sale cannot be quoted beforehand.</summary>
    private sealed class OnlyInCheckout(PiranhaCommerceDbContext db) : IShippingRateProvider
    {
        public string Key => "only-in-checkout";
        public string Title => "Only in checkout";

        public Task<decimal?> PriceAsync(ShippingRateRequest request, CancellationToken ct = default) =>
            Task.FromResult<decimal?>(db.Database.CurrentTransaction is null ? null : 4m);
    }

    private sealed class LostConnection : System.Data.Common.DbException;

    public sealed class OwnTaxFactory : PiranhaCommerceFactory
    {
        public TaxProbe Probe { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(s => { s.AddSingleton(Probe); s.RemoveAll<ITaxProvider>(); s.AddTaxProvider<TestTax>(); s.AddShippingRateProvider<OnlyInCheckout>(); });
        }
    }

    private static async Task<ProductDto> Stocked(HttpClient c, decimal price)
    {
        var p = await Read<ProductDto>(await c.PostAsJsonAsync("/api/v1/products", new ProductInput { Name = "T " + Tag(), Price = price }));
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/products/{p.Id}/listing", new ProductListingInput { Published = true })).StatusCode);
        await c.PostAsJsonAsync($"/api/v1/products/{p.Id}/stock/adjustments", new StockAdjustmentInput { Delta = 100, Reason = "Delivery" });
        return p;
    }

    /// <summary>A basket of two products (added dearest first) with a manual shipping method at 4.00.</summary>
    private async Task<(HttpClient C, BasketDto Basket, Guid MethodId, ProductDto Dear, ProductDto Cheap)> SceneAsync()
    {
        factory.Probe.Fault = Fault.None;
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var method = await Read<ShippingMethodDto>(await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods", new ShippingMethodInput { Name = "M " + Tag(), Provider = "manual" }));
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsync($"/api/v1/shipping-manual/methods/{method.Id}/rates",
            JsonContent.Create(new { rates = new[] { new { countryCode = "*", price = 4m } } }))).StatusCode);
        var dear = await Stocked(c, 30m);
        var cheap = await Stocked(c, 7m);
        var basket = await Read<BasketDto>(await c.PostAsJsonAsync("/api/v1/baskets", new BasketCreateInput()));
        await c.PutAsJsonAsync($"/api/v1/baskets/{basket.Id}/lines/{dear.Id}", new BasketLineInput { Quantity = 1 });
        await c.PutAsJsonAsync($"/api/v1/baskets/{basket.Id}/lines/{cheap.Id}", new BasketLineInput { Quantity = 2 });
        return (c, basket, method.Id, dear, cheap);
    }

    private static Task<HttpResponseMessage> Quote(HttpClient c, BasketDto b, Guid methodId) =>
        c.PostAsJsonAsync($"/api/v1/baskets/{b.Id}/quote", new QuoteInput { ShippingMethodId = methodId, CountryCode = "GB" });

    private static Task<HttpResponseMessage> Checkout(HttpClient c, BasketDto b, Guid methodId) =>
        c.PostAsJsonAsync($"/api/v1/baskets/{b.Id}/checkout", new CheckoutInput
        {
            Email = $"tax-{Tag()}@example.com", ShippingMethodId = methodId,
            ShippingAddress = new AddressInput { Line1 = "1 High St", City = "Leeds", CountryCode = "gb", PostalCode = "LS1 1UR" },
        });

    [Fact]
    public async Task The_shops_own_provider_works_out_the_quote_and_the_order_alike()
    {
        var (c, basket, method, dear, cheap) = await SceneAsync();
        var quote = await Read<QuoteDto>(await Quote(c, basket, method));
        // 3.00 on 30.00, 1.40 on 14.00, 0.20 on 4.00 of shipping.
        Assert.Equal((4.6m, 52.6m, 0.2m), (quote.TaxTotal, quote.Total, quote.ShippingTax));
        Assert.Equal(3m, quote.Lines!.Single(l => l.ProductId == dear.Id).TaxAmount);
        Assert.Equal(1.4m, quote.Lines!.Single(l => l.ProductId == cheap.Id).TaxAmount);

        factory.Probe.PreparedOn = factory.Probe.CalculatedOn = null;
        factory.Probe.CalculatedInsideTransaction = null;
        var placed = await Checkout(c, basket, method);
        Assert.True(placed.IsSuccessStatusCode, await placed.Content.ReadAsStringAsync());
        var order = await Read<OrderDto>(placed);
        Assert.Equal((4.6m, 52.6m), (order.TaxTotal, order.Total));
        Assert.Equal(3m, order.Lines.Single(l => l.ProductId == dear.Id).TaxAmount);
        Assert.Equal(1.4m, order.Lines.Single(l => l.ProductId == cheap.Id).TaxAmount);
        // Prepared aside, on a context of its own; calculated on the checkout's.
        Assert.NotNull(factory.Probe.PreparedOn);
        Assert.NotSame(factory.Probe.PreparedOn, factory.Probe.CalculatedOn);
        Assert.True(factory.Probe.CalculatedInsideTransaction);
    }

    [Fact]
    public async Task Staff_checking_out_for_a_customer_with_group_prices_is_taxed_on_what_that_customer_pays()
    {
        var (c, basket, method, dear, _) = await SceneAsync();
        var customer = await Read<CustomerDto>(await c.PostAsJsonAsync("/api/v1/customers", new CustomerInput { Email = $"tax-{Tag()}@example.com", FirstName = "Sam", LastName = "Lee" }));
        var group = await Read<CustomerGroupDto>(await c.PostAsJsonAsync("/api/v1/customer-groups", new CustomerGroupInput { Name = "G " + Tag() }));
        await c.PutAsync($"/api/v1/customer-groups/{group.Id}/members/{customer.Id}", null);
        await c.PutAsJsonAsync($"/api/v1/products/{dear.Id}/group-prices/{group.Id}", new GroupPriceInput { Price = 20m });

        // The basket is nobody's; the order is placed for the customer.
        var placed = await c.PostAsJsonAsync($"/api/v1/baskets/{basket.Id}/checkout", new CheckoutInput
        {
            Email = customer.Email, CustomerId = customer.Id, ShippingMethodId = method,
            ShippingAddress = new AddressInput { Line1 = "1 High St", City = "Leeds", CountryCode = "GB" },
        });
        Assert.True(placed.IsSuccessStatusCode, await placed.Content.ReadAsStringAsync());
        var order = await Read<OrderDto>(placed);
        Assert.Equal((34m, 3.6m), (order.Subtotal, order.TaxTotal)); // 10% of 20.00 + 14.00, and 5% of 4.00
    }

    [Theory]
    [InlineData(Fault.Prepare, HttpStatusCode.BadRequest)]
    [InlineData(Fault.Calculate, HttpStatusCode.BadRequest)]
    [InlineData(Fault.BadFigures, HttpStatusCode.BadRequest)]
    public async Task A_provider_that_cannot_answer_stops_the_sale_rather_than_charging_no_tax(Fault fault, HttpStatusCode expected)
    {
        var (c, basket, method, _, _) = await SceneAsync();
        factory.Probe.Fault = fault;
        try
        {
            Assert.Equal(expected, (await Quote(c, basket, method)).StatusCode);
            Assert.Equal(expected, (await Checkout(c, basket, method)).StatusCode);
            Assert.Equal(BasketStatus.Open, (await Read<BasketDto>(await c.GetAsync($"/api/v1/baskets/{basket.Id}"))).Status);
        }
        finally { factory.Probe.Fault = Fault.None; }
    }

    [Fact]
    public async Task A_database_error_is_passed_on_rather_than_reported_as_tax_that_cannot_be_worked_out()
    {
        var (c, basket, method, _, _) = await SceneAsync();
        factory.Probe.Fault = Fault.Database;
        try
        {
            Assert.Equal(HttpStatusCode.InternalServerError, (await Quote(c, basket, method)).StatusCode);
            Assert.Equal(HttpStatusCode.InternalServerError, (await Checkout(c, basket, method)).StatusCode);
            Assert.Equal(BasketStatus.Open, (await Read<BasketDto>(await c.GetAsync($"/api/v1/baskets/{basket.Id}"))).Status);
        }
        finally { factory.Probe.Fault = Fault.None; }
    }

    [Fact]
    public async Task An_order_is_refused_when_what_is_being_bought_changed_after_the_provider_was_asked()
    {
        var (c, basket, method, _, _) = await SceneAsync();
        factory.Probe.Fault = Fault.PriceChanges;
        try
        {
            Assert.Equal(HttpStatusCode.Conflict, (await Checkout(c, basket, method)).StatusCode);
            Assert.Equal(BasketStatus.Open, (await Read<BasketDto>(await c.GetAsync($"/api/v1/baskets/{basket.Id}"))).Status);
        }
        finally { factory.Probe.Fault = Fault.None; }
        Assert.True((await Checkout(c, basket, method)).IsSuccessStatusCode);
    }

    [Fact]
    public async Task An_order_is_never_taxed_without_the_providers_preparation()
    {
        var (c, basket, _, _, _) = await SceneAsync();
        var method = await Read<ShippingMethodDto>(await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods",
            new ShippingMethodInput { Name = "M " + Tag(), Provider = "only-in-checkout" }));
        try
        {
            var before = factory.Probe.Calculations;
            var refused = await Checkout(c, basket, method.Id);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Contains("Tax could not be worked out", await refused.Content.ReadAsStringAsync());
            Assert.Equal(before, factory.Probe.Calculations);
            Assert.Equal(BasketStatus.Open, (await Read<BasketDto>(await c.GetAsync($"/api/v1/baskets/{basket.Id}"))).Status);
        }
        finally { await c.DeleteAsync($"/api/v1/configuration/shipping-methods/{method.Id}"); }
    }

    [Fact]
    public async Task Prices_are_shown_with_the_providers_rate_and_without_tax_when_it_cannot_say()
    {
        var (c, _, _, dear, _) = await SceneAsync();
        async Task<ShopperPriceDto> Price() =>
            (await Read<List<ShopperPriceDto>>(await c.GetAsync($"/api/v1/storefront/guest/prices?productIds={dear.Id}&countryCode=GB"))).Single();

        var shown = await Price();
        Assert.Equal((10m, 33m), (shown.TaxRate, shown.PriceIncludingTax));
        factory.Probe.Fault = Fault.Prepare;
        try
        {
            var without = await Price();
            Assert.Equal((30m, null, null), (without.Price, without.TaxRate, without.PriceIncludingTax));
        }
        finally { factory.Probe.Fault = Fault.None; }
    }

    /// <summary>A host's own wrapper round the basket service, for example one that logs or caches.</summary>
    public class Wrapper : System.Reflection.DispatchProxy
    {
        public IBasketService Inner { get; set; } = null!;
        protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args) => method!.Invoke(Inner, args);

        public static IBasketService Round(IBasketService inner)
        {
            var wrapper = Create<IBasketService, Wrapper>();
            ((Wrapper)(object)wrapper).Inner = inner;
            return wrapper;
        }
    }

    [Fact]
    public async Task Checkout_still_works_when_the_host_wraps_the_basket_service()
    {
        var (_, basket, method, _, _) = await SceneAsync();
        using var wrapped = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            var original = s.Last(d => d.ServiceType == typeof(IBasketService));
            s.AddScoped<IBasketService>(sp => Wrapper.Round((IBasketService)original.ImplementationFactory!(sp)));
        }));
        var c = wrapped.CreateClient();
        var placed = await c.PostAsJsonAsync($"/api/v1/storefront/guest/baskets/{basket.Id}/checkout", new CheckoutInput
        {
            Email = $"tax-{Tag()}@example.com", ShippingMethodId = method,
            ShippingAddress = new AddressInput { Line1 = "1 High St", City = "Leeds", CountryCode = "GB" },
        });
        Assert.True(placed.IsSuccessStatusCode, await placed.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_provider_left_behind_for_being_slow_does_not_upset_what_comes_next()
    {
        var (_, basket, method, dear, _) = await SceneAsync();
        using var impatient = factory.WithWebHostBuilder(b => b.UseSetting("PiranhaCommerce:Ecommerce:TaxQuoteTimeoutSeconds", "1"));
        var c = impatient.CreateClient();
        factory.Probe.Fault = Fault.Slow;
        try
        {
            // The provider is still busy with its query when the shop carries on with its own.
            var prices = await c.GetAsync($"/api/v1/storefront/guest/prices?productIds={dear.Id}&countryCode=GB");
            Assert.True(prices.IsSuccessStatusCode, await prices.Content.ReadAsStringAsync());
            Assert.Null((await Read<List<ShopperPriceDto>>(prices)).Single().PriceIncludingTax);

            var refused = await c.PostAsJsonAsync($"/api/v1/storefront/guest/baskets/{basket.Id}/checkout", new CheckoutInput
            {
                Email = $"tax-{Tag()}@example.com", ShippingMethodId = method,
                ShippingAddress = new AddressInput { Line1 = "1 High St", City = "Leeds", CountryCode = "GB" },
            });
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        }
        finally { factory.Probe.Fault = Fault.None; }
    }

    private sealed class Recorder : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Warnings { get; } = new();
        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (level == LogLevel.Warning) Warnings.Enqueue(formatter(state, exception));
        }
        public void Dispose() { }
    }

    [Fact]
    public async Task A_price_lookup_the_provider_fails_is_logged_without_the_providers_message()
    {
        var (_, _, _, dear, _) = await SceneAsync();
        var log = new Recorder();
        using var watched = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<ILoggerProvider>(log)));
        var c = watched.CreateClient();
        factory.Probe.Fault = Fault.Prepare;
        try { Assert.True((await c.GetAsync($"/api/v1/storefront/guest/prices?productIds={dear.Id}&countryCode=GB")).IsSuccessStatusCode); }
        finally { factory.Probe.Fault = Fault.None; }

        var warning = Assert.Single(log.Warnings, w => w.StartsWith("Tax provider", StringComparison.Ordinal));
        Assert.Contains("test-tax", warning);
        Assert.Contains(nameof(HttpRequestException), warning);
        Assert.DoesNotContain("The tax service is down", warning);
    }

    [Fact]
    public async Task A_calculation_that_runs_too_long_is_stopped_and_the_sale_refused()
    {
        var (_, basket, method, _, _) = await SceneAsync();
        using var impatient = factory.WithWebHostBuilder(b => b.UseSetting("PiranhaCommerce:Ecommerce:TaxQuoteTimeoutSeconds", "1"));
        var c = impatient.CreateClient();
        factory.Probe.Fault = Fault.SlowCalculation;
        try
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var quote = await c.PostAsJsonAsync($"/api/v1/storefront/guest/baskets/{basket.Id}/quote", new QuoteInput { ShippingMethodId = method, CountryCode = "GB" });
            var placed = await c.PostAsJsonAsync($"/api/v1/storefront/guest/baskets/{basket.Id}/checkout", new CheckoutInput
            {
                Email = $"tax-{Tag()}@example.com", ShippingMethodId = method,
                ShippingAddress = new AddressInput { Line1 = "1 High St", City = "Leeds", CountryCode = "GB" },
            });
            var taken = clock.Elapsed;
            var seen = $"After {taken.TotalSeconds:0.0}s. Quote {(int)quote.StatusCode}: {await quote.Content.ReadAsStringAsync()} Order {(int)placed.StatusCode}: {await placed.Content.ReadAsStringAsync()}";
            Assert.True(quote.StatusCode == HttpStatusCode.BadRequest && placed.StatusCode == HttpStatusCode.BadRequest, seen);
            Assert.True(taken < TimeSpan.FromSeconds(15), seen);
        }
        finally { factory.Probe.Fault = Fault.None; }
        Assert.Equal(BasketStatus.Open, (await Read<BasketDto>(await c.GetAsync($"/api/v1/storefront/guest/baskets/{basket.Id}"))).Status);
    }

    private sealed class OtherTax : ITaxProvider
    {
        public string Key => "other";
        public string Title => "Other";
        public Task<TaxResult?> CalculateAsync(TaxRequest request, object? prepared, CancellationToken ct = default) => Task.FromResult<TaxResult?>(null);
        public Task<IReadOnlyDictionary<Guid, decimal>> RatesAsync(string countryCode, IReadOnlyCollection<Guid> taxClassIds, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, decimal>>(new Dictionary<Guid, decimal>());
    }

    [Theory]
    [InlineData(0, "No tax provider is installed")]
    [InlineData(2, "A shop has one tax provider")]
    public async Task A_shop_does_not_start_without_exactly_one_tax_provider(int count, string message)
    {
        var services = new ServiceCollection();
        new EcommercePlugin().ConfigureServices(services);
        var check = services.Single(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType?.Name == "TaxProviderCheck").ImplementationType!;

        var mine = new ServiceCollection();
        if (count == 2) { mine.AddTaxProvider<OtherTax>(); mine.AddScoped<ITaxProvider, OtherTax>(); }
        await using var provider = mine.BuildServiceProvider();

        var hosted = (IHostedService)ActivatorUtilities.CreateInstance(provider, check);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => hosted.StartAsync(default));
        Assert.StartsWith(message, error.Message);
    }
}
