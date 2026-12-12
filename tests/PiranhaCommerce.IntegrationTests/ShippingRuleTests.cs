using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>The shop's own rules for when a shipping method is offered, and several carriers asked at once.</summary>
public class ShippingRuleTests(ShippingRuleTests.RuleFactory factory) : IClassFixture<ShippingRuleTests.RuleFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static string Tag() => Guid.NewGuid().ToString("N")[..8];
    private static async Task<T> Read<T>(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<T>(Json))!;

    /// <summary>Lets the test carriers wait for each other (to show they are asked together) or hang (to show the time limit).</summary>
    public sealed class GateProbe
    {
        public volatile bool Armed;
        public volatile bool Slow;
        public int Arrived;
        public TaskCompletionSource Both = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Reset() { Arrived = 0; Both = new(TaskCreationOptions.RunContinuationsAsynchronously); }
    }

    /// <summary>
    /// Charges 1.00. When armed, Prepare waits until the other gate carrier has started too: asked one after the other, the first would wait
    /// past the three-second limit and be left out, so both being offered shows they were asked at the same time.
    /// </summary>
    private abstract class GateCarrier(GateProbe probe) : IShippingRateProvider
    {
        public abstract string Key { get; }
        public string Title => Key;

        public async Task<object?> PrepareAsync(ShippingParcel parcel, CancellationToken ct = default)
        {
            if (!probe.Armed) return 1m;
            if (Interlocked.Increment(ref probe.Arrived) == 2) probe.Both.TrySetResult();
            await probe.Both.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            return 1m;
        }

        public Task<decimal?> PriceAsync(ShippingRateRequest request, CancellationToken ct = default) => Task.FromResult(request.Prepared as decimal?);
    }

    private sealed class GateA(GateProbe p) : GateCarrier(p) { public override string Key => "gate-a"; }
    private sealed class GateB(GateProbe p) : GateCarrier(p) { public override string Key => "gate-b"; }

    /// <summary>Charges 2.00, or never answers (and ignores its cancellation token) when the probe says so.</summary>
    private sealed class SlowCarrier(GateProbe probe) : IShippingRateProvider
    {
        public string Key => "slow-carrier";
        public string Title => "Slow carrier";

        public async Task<object?> PrepareAsync(ShippingParcel parcel, CancellationToken ct = default)
        {
            if (probe.Slow) await Task.Delay(Timeout.Infinite, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
            return 2m;
        }

        public Task<decimal?> PriceAsync(ShippingRateRequest request, CancellationToken ct = default) => Task.FromResult(request.Prepared as decimal?);
    }

    public sealed class RuleFactory : PiranhaCommerceFactory
    {
        public GateProbe Probe { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("PiranhaCommerce:Ecommerce:ShippingQuoteTimeoutSeconds", "3");
            builder.ConfigureTestServices(s =>
            {
                s.AddSingleton(Probe);
                s.AddShippingRateProvider<GateA>();
                s.AddShippingRateProvider<GateB>();
                s.AddShippingRateProvider<SlowCarrier>();
            });
        }
    }

    private static async Task<ShippingMethodDto> Method(HttpClient c, ShippingMethodInput input, decimal price = 4m)
    {
        input.Name = input.Name.Length == 0 ? "Rule " + Tag() : input.Name;
        var r = await ShippingTest.PostMethodAsync(c, input, price);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await Read<ShippingMethodDto>(r);
    }

    private static async Task<ShippingMethodDto> CarrierMethod(HttpClient c, string provider)
    {
        var r = await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods", new ShippingMethodInput { Name = provider + " " + Tag(), Provider = provider });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await Read<ShippingMethodDto>(r);
    }

    private static async Task<ProductDto> Product(HttpClient c, decimal price, int grams)
    {
        var p = await Read<ProductDto>(await c.PostAsJsonAsync("/api/v1/products", new ProductInput { Name = "R " + Tag(), Price = price }));
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/products/{p.Id}/listing", new ProductListingInput { Published = true, WeightGrams = grams })).StatusCode);
        await c.PostAsJsonAsync($"/api/v1/products/{p.Id}/stock/adjustments", new StockAdjustmentInput { Delta = 100, Reason = "Delivery" });
        return p;
    }

    private static async Task<BasketDto> Basket(HttpClient c, ProductDto p, int quantity = 1, Guid? customer = null)
    {
        var basket = await Read<BasketDto>(await c.PostAsJsonAsync("/api/v1/baskets", new BasketCreateInput { CustomerId = customer }));
        await c.PutAsJsonAsync($"/api/v1/baskets/{basket.Id}/lines/{p.Id}", new BasketLineInput { Quantity = quantity });
        return basket;
    }

    private static async Task<List<ShippingOptionDto>> Options(HttpClient c, BasketDto b, string country = "GB", string? postcode = null)
    {
        var r = await c.GetAsync($"/api/v1/baskets/{b.Id}/shipping-options?countryCode={country}" + (postcode is null ? "" : "&postalCode=" + Uri.EscapeDataString(postcode)));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await Read<List<ShippingOptionDto>>(r);
    }

    private static Task<HttpResponseMessage> Quote(HttpClient c, BasketDto b, Guid method, string country = "GB", string? postcode = null) =>
        c.PostAsJsonAsync($"/api/v1/baskets/{b.Id}/quote", new QuoteInput { ShippingMethodId = method, CountryCode = country, PostalCode = postcode });

    private static Task<HttpResponseMessage> Checkout(HttpClient c, BasketDto b, Guid method, string country = "GB", string postcode = "LS1 1UR", Guid? customer = null) =>
        c.PostAsJsonAsync($"/api/v1/baskets/{b.Id}/checkout", new CheckoutInput
        {
            Email = $"rules-{Tag()}@example.com", ShippingMethodId = method, CustomerId = customer,
            ShippingAddress = new AddressInput { Line1 = "1 High St", City = "Leeds", CountryCode = country, PostalCode = postcode },
        });

    /// <summary>Not in the options, refused by the quote, and refused at checkout (the basket stays open).</summary>
    private static async Task AssertRefused(HttpClient c, BasketDto b, Guid method, string country = "GB", string postcode = "LS1 1UR", Guid? customer = null)
    {
        Assert.DoesNotContain(await Options(c, b, country, postcode), o => o.Id == method);
        Assert.Equal(HttpStatusCode.BadRequest, (await Quote(c, b, method, country, postcode)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Checkout(c, b, method, country, postcode, customer)).StatusCode);
        Assert.Equal(BasketStatus.Open, (await Read<BasketDto>(await c.GetAsync($"/api/v1/baskets/{b.Id}"))).Status);
    }

    private static async Task AssertOffered(HttpClient c, BasketDto b, Guid method, string country = "GB", string? postcode = null)
    {
        Assert.Contains(await Options(c, b, country, postcode), o => o.Id == method);
        Assert.Equal(HttpStatusCode.OK, (await Quote(c, b, method, country, postcode)).StatusCode);
    }

    [Fact]
    public async Task A_method_limited_to_countries_or_a_zone_is_only_offered_there()
    {
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var prefix = "Z" + Tag()[..4].ToUpperInvariant();
        var zone = await Read<ShippingZoneDto>(await c.PostAsJsonAsync("/api/v1/configuration/shipping-zones",
            new ShippingZoneInput { Name = "Rule zone " + Tag(), Regions = [new() { CountryCode = "GB", PostcodePrefixes = [prefix] }] }, Json));
        var irish = await Method(c, new ShippingMethodInput { Countries = ["ie"] });
        var zoned = await Method(c, new ShippingMethodInput { ZoneIds = [zone.Id] });
        var p = await Product(c, 10m, 500);

        await AssertRefused(c, await Basket(c, p), irish.Id);
        await AssertOffered(c, await Basket(c, p), irish.Id, "IE");
        await AssertRefused(c, await Basket(c, p), zoned.Id);
        await AssertOffered(c, await Basket(c, p), zoned.Id, "GB", prefix + " 1AA");
        Assert.Equal(HttpStatusCode.OK, (await Checkout(c, await Basket(c, p), zoned.Id, "GB", prefix + " 1AA")).StatusCode);

        // The zone is in use, so it cannot be deleted.
        var delete = await c.DeleteAsync($"/api/v1/configuration/shipping-zones/{zone.Id}");
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        Assert.Contains("shipping methods", await delete.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Weight_and_basket_value_limits_use_the_parcel_and_the_goods_after_discounts()
    {
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var light = await Method(c, new ShippingMethodInput { MaxWeightGrams = 1000 });
        var bigSpend = await Method(c, new ShippingMethodInput { MinGoodsValue = 20m, MaxGoodsValue = 100m });
        var p = await Product(c, 12m, 600);

        await AssertOffered(c, await Basket(c, p, 1), light.Id);       // 600 g
        await AssertRefused(c, await Basket(c, p, 2), light.Id);       // 1.2 kg
        await AssertRefused(c, await Basket(c, p, 1), bigSpend.Id);    // 12.00
        await AssertOffered(c, await Basket(c, p, 2), bigSpend.Id);    // 24.00
        await AssertRefused(c, await Basket(c, p, 9), bigSpend.Id);    // 108.00

        // 24.00 less a 25% code is 18.00: under the minimum.
        var code = "RULE" + Tag().ToUpperInvariant();
        Assert.Equal(HttpStatusCode.Created, (await c.PostAsJsonAsync("/api/v1/promotions/discounts",
            new DiscountRuleInput { Name = "Rule test " + code, Code = code, Kind = DiscountKind.PercentOff, Value = 25m, AllProducts = true }, Json)).StatusCode);
        var discounted = await Basket(c, p, 2);
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync($"/api/v1/baskets/{discounted.Id}/promo", new CodeInput { Code = code })).StatusCode);
        await AssertRefused(c, discounted, bigSpend.Id);
    }

    [Fact]
    public async Task A_method_for_a_customer_group_is_only_offered_to_its_members()
    {
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var group = await Read<CustomerGroupDto>(await c.PostAsJsonAsync("/api/v1/customer-groups", new CustomerGroupInput { Name = "Trade " + Tag() }));
        var trade = await Method(c, new ShippingMethodInput { CustomerGroupId = group.Id });
        var member = await Read<CustomerDto>(await c.PostAsJsonAsync("/api/v1/customers", new CustomerInput { Email = $"trade-{Tag()}@example.com" }));
        var other = await Read<CustomerDto>(await c.PostAsJsonAsync("/api/v1/customers", new CustomerInput { Email = $"retail-{Tag()}@example.com" }));
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsync($"/api/v1/customer-groups/{group.Id}/members/{member.Id}", null)).StatusCode);
        var p = await Product(c, 10m, 500);

        await AssertRefused(c, await Basket(c, p), trade.Id);                                       // a guest
        await AssertRefused(c, await Basket(c, p, customer: other.Id), trade.Id, customer: other.Id);
        var theirs = await Basket(c, p, customer: member.Id);
        await AssertOffered(c, theirs, trade.Id);
        Assert.Equal(HttpStatusCode.OK, (await Checkout(c, theirs, trade.Id, customer: member.Id)).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await c.DeleteAsync($"/api/v1/customer-groups/{group.Id}")).StatusCode);
    }

    [Fact]
    public async Task Goods_a_method_cannot_carry_stop_it_being_offered()
    {
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var bulky = await Read<CategoryDto>(await c.PostAsJsonAsync("/api/v1/categories", new CategoryInput { Name = "Bulky " + Tag() }));
        var sofas = await Read<CategoryDto>(await c.PostAsJsonAsync("/api/v1/categories", new CategoryInput { Name = "Sofas " + Tag(), ParentId = bulky.Id }));
        var sofa = await Product(c, 300m, 500);
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync($"/api/v1/products/{sofa.Id}/categories", new ProductCategoriesInput { CategoryIds = [sofas.Id] })).StatusCode);
        var battery = await Product(c, 5m, 100);
        var mug = await Product(c, 8m, 300);
        var post = await Method(c, new ShippingMethodInput { ExcludedCategoryIds = [bulky.Id], ExcludedProductIds = [battery.Id] });

        await AssertOffered(c, await Basket(c, mug), post.Id);
        await AssertRefused(c, await Basket(c, sofa), post.Id);    // in a sub-category of an excluded one
        var withBattery = await Basket(c, mug);
        await c.PutAsJsonAsync($"/api/v1/baskets/{withBattery.Id}/lines/{battery.Id}", new BasketLineInput { Quantity = 1 });
        await AssertRefused(c, withBattery, post.Id);

        var listed = (await Read<List<ShippingMethodDto>>(await c.GetAsync("/api/v1/configuration/shipping-methods"))).Single(m => m.Id == post.Id);
        Assert.Equal([bulky.Id], listed.ExcludedCategories.Select(x => x.Id));
        Assert.Equal(battery.Name, Assert.Single(listed.ExcludedProducts).Name);
    }

    [Fact]
    public async Task Saving_a_method_back_keeps_its_rules_and_bad_rules_are_refused()
    {
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var group = await Read<CustomerGroupDto>(await c.PostAsJsonAsync("/api/v1/customer-groups", new CustomerGroupInput { Name = "Keep " + Tag() }));
        var m = await Method(c, new ShippingMethodInput
        {
            Countries = ["GB", "ie", "GB"], MinWeightGrams = 10, MaxWeightGrams = 5000, MinGoodsValue = 1m, MaxGoodsValue = 500m,
            CustomerGroupId = group.Id, OptionGroup = " Standard ",
        });
        Assert.Equal(["GB", "IE"], m.Countries);
        Assert.Equal("Standard", m.OptionGroup);

        var input = m.ToInput();
        input.Active = false;
        var saved = await Read<ShippingMethodDto>(await c.PutAsJsonAsync($"/api/v1/configuration/shipping-methods/{m.Id}", input));
        Assert.False(saved.Active);
        Assert.Equal(m.Countries, saved.Countries);
        Assert.Equal((10, 5000, 1m, 500m, group.Id, "Standard"),
            (saved.MinWeightGrams!.Value, saved.MaxWeightGrams!.Value, saved.MinGoodsValue!.Value, saved.MaxGoodsValue!.Value, saved.CustomerGroupId!.Value, saved.OptionGroup));

        // Changing part of a list keeps the rest; leaving a limit out clears it.
        input = saved.ToInput();
        input.Countries = ["IE", "fr"];
        input.MaxWeightGrams = null;
        var changed = await Read<ShippingMethodDto>(await c.PutAsJsonAsync($"/api/v1/configuration/shipping-methods/{m.Id}", input));
        Assert.Equal(["FR", "IE"], changed.Countries);
        Assert.Null(changed.MaxWeightGrams);
        Assert.Equal(10, changed.MinWeightGrams);

        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods", new ShippingMethodInput { Name = "Bad", Countries = ["GBR"] })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods", new ShippingMethodInput { Name = "Bad", MinWeightGrams = 10, MaxWeightGrams = 5 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods", new ShippingMethodInput { Name = "Bad", ZoneIds = [Guid.NewGuid()] })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/configuration/shipping-methods", new ShippingMethodInput { Name = "Bad", CustomerGroupId = Guid.NewGuid() })).StatusCode);
    }

    [Fact]
    public async Task Methods_in_one_option_group_show_as_the_cheapest_and_options_match_the_quote()
    {
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var group = "Std " + Tag();
        var dear = await Method(c, new ShippingMethodInput { OptionGroup = group, Position = 1 }, 5m);
        var cheap = await Method(c, new ShippingMethodInput { OptionGroup = group.ToUpperInvariant(), Position = 2 }, 3m);
        var free = await Method(c, new ShippingMethodInput { FreeOver = 10m }, 6m);
        var p = await Product(c, 12m, 500);
        var basket = await Basket(c, p);

        var options = await Options(c, basket);
        Assert.Contains(options, o => o.Id == cheap.Id && o.Price == 3m);
        Assert.DoesNotContain(options, o => o.Id == dear.Id);
        Assert.Contains(options, o => o.Id == free.Id && o.Price == 0m);
        // Display only: the dearer one can still be chosen, and costs what it costs.
        Assert.Equal(5m, (await Read<QuoteDto>(await Quote(c, basket, dear.Id))).ShippingTotal);

        // Every option shows what the quote then charges, whichever provider prices it.
        foreach (var o in options)
            Assert.Equal(o.Price, (await Read<QuoteDto>(await Quote(c, basket, o.Id))).ShippingTotal);
    }

    [Fact]
    public async Task Carriers_are_asked_together_and_one_that_hangs_is_left_out()
    {
        var c = await factory.CreateAuthenticatedApiClientAsync();
        var a = await CarrierMethod(c, "gate-a");
        var b = await CarrierMethod(c, "gate-b");
        var slow = await CarrierMethod(c, "slow-carrier");
        var p = await Product(c, 10m, 500);
        var basket = await Basket(c, p);

        try
        {
            factory.Probe.Reset();
            factory.Probe.Armed = true;
            var options = await Options(c, basket);
            Assert.True(factory.Probe.Both.Task.IsCompleted); // each waited for the other ...
            Assert.Contains(options, o => o.Id == a.Id);       // ... and neither ran out of time doing so
            Assert.Contains(options, o => o.Id == b.Id);
        }
        finally { factory.Probe.Armed = false; }

        try
        {
            factory.Probe.Slow = true;
            var started = DateTime.UtcNow;
            var options = await Options(c, basket);
            Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(20)); // the time limit, not the carrier, decided
            Assert.DoesNotContain(options, o => o.Id == slow.Id);
            Assert.Contains(options, o => o.Id == a.Id && o.Price == 1m);
            Assert.Equal(HttpStatusCode.BadRequest, (await Quote(c, basket, slow.Id)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await Checkout(c, basket, slow.Id)).StatusCode);
        }
        finally { factory.Probe.Slow = false; }

        Assert.Contains(await Options(c, basket), o => o.Id == slow.Id && o.Price == 2m);
        Assert.Equal(HttpStatusCode.OK, (await Checkout(c, basket, slow.Id)).StatusCode);
    }
}
