using System.ComponentModel.DataAnnotations;
using PiranhaCommerce.Core.Audit;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A way of getting an order to the buyer. What it costs is worked out by its <see cref="Provider"/> (see <see cref="IShippingRateProvider"/>);
/// the shop then applies <see cref="FreeOver"/> and any free-shipping discount.
/// </summary>
[Audited]
public class ShippingMethod : AuditableEntity
{
    public required string Name { get; set; }
    /// <summary>The <see cref="IShippingRateProvider.Key"/> that prices this method.</summary>
    public string Provider { get; set; } = "manual";
    /// <summary>Shipping is free when the basket subtotal reaches this amount.</summary>
    public decimal? FreeOver { get; set; }
    public bool Active { get; set; } = true;
    public int Position { get; set; }

    // The shop's own rules for when the method is offered, checked before the provider is asked (see ShippingRules). Empty: no limit.
    // Destinations and goods it cannot carry are kept in ShippingMethodCountry, ShippingMethodZone and the two exclusion tables.

    /// <summary>Offered only when the parcel weighs at least this much.</summary>
    public int? MinWeightGrams { get; set; }
    /// <summary>Offered only when the parcel weighs no more than this.</summary>
    public int? MaxWeightGrams { get; set; }
    /// <summary>Offered only when the goods after discounts cost at least this.</summary>
    public decimal? MinGoodsValue { get; set; }
    /// <summary>Offered only when the goods after discounts cost no more than this.</summary>
    public decimal? MaxGoodsValue { get; set; }
    /// <summary>Offered only to signed-in members of this group.</summary>
    public Guid? CustomerGroupId { get; set; }
    /// <summary>Methods with the same group name are shown as one choice: only the cheapest of them is in the shipping options.</summary>
    public string? OptionGroup { get; set; }
}

/// <summary>
/// A kind of goods taxed alike (Standard, Reduced, Zero ...). Each product has one (the default class when none is chosen), and the
/// shop's <see cref="ITaxProvider"/> decides what each class is charged, so the same country can charge different rates on different goods.
/// </summary>
[Audited]
public class TaxClass : AuditableEntity
{
    public required string Name { get; set; }

    /// <summary>The class of products with none chosen, and of shipping. Exactly one class is the default.</summary>
    public bool IsDefault { get; set; }
}

public static class TaxClasses
{
    /// <summary>The "Standard" class every store starts with (and every tax rule created before classes existed belongs to, in the manual tax package).</summary>
    public static readonly Guid StandardId = new("00000000-0000-0000-0000-0000000000a1");
}

/// <summary>
/// A shipping method and its rules. Saving replaces everything: the rule fields left out are cleared (only <see cref="Provider"/> is kept when left out),
/// so send back what <see cref="ShippingMethodDto"/> gave when changing one thing.
/// </summary>
public sealed class ShippingMethodInput : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 1)] public string Name { get; set; } = "";
    /// <summary>The provider that prices the method (see <c>GET /configuration/shipping-providers</c>). Left out: the only one installed, or "manual".</summary>
    [StringLength(50)] public string? Provider { get; set; }
    [Range(0, 1_000_000_000)] public decimal? FreeOver { get; set; }
    public bool Active { get; set; } = true;
    [Range(0, 10_000)] public int Position { get; set; }

    /// <summary>Only to these countries (two letters) and <see cref="ZoneIds"/>. Both empty: everywhere the provider prices.</summary>
    [MaxLength(300)] public List<string> Countries { get; set; } = [];
    /// <summary>Only to these shipping zones. A zone drawn by postcode only matches once the buyer has given a postcode.</summary>
    [MaxLength(100)] public List<Guid> ZoneIds { get; set; } = [];
    [Range(0, 100_000_000)] public int? MinWeightGrams { get; set; }
    [Range(0, 100_000_000)] public int? MaxWeightGrams { get; set; }
    /// <summary>The goods after discounts, as for "free over".</summary>
    [Range(0, 1_000_000_000)] public decimal? MinGoodsValue { get; set; }
    [Range(0, 1_000_000_000)] public decimal? MaxGoodsValue { get; set; }
    /// <summary>Only for signed-in members of this group.</summary>
    public Guid? CustomerGroupId { get; set; }
    /// <summary>Not offered when the basket holds any of these products.</summary>
    [MaxLength(500)] public List<Guid> ExcludedProductIds { get; set; } = [];
    /// <summary>Not offered when the basket holds a product in any of these categories or their sub-categories.</summary>
    [MaxLength(100)] public List<Guid> ExcludedCategoryIds { get; set; } = [];
    /// <summary>Methods with the same name here show as one choice in the shipping options: the cheapest of them.</summary>
    [StringLength(50)] public string? OptionGroup { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Countries.Any(c => !System.Text.RegularExpressions.Regex.IsMatch(c ?? "", "^[A-Za-z]{2}$")))
            yield return new("Use two-letter country codes such as GB.", [nameof(Countries)]);
        if (MinWeightGrams is { } minW && MaxWeightGrams is { } maxW && maxW < minW)
            yield return new("The most it can weigh must be at least the least.", [nameof(MaxWeightGrams)]);
        if (MinGoodsValue is { } minV && MaxGoodsValue is { } maxV && maxV < minV)
            yield return new("The highest basket value must be at least the lowest.", [nameof(MaxGoodsValue)]);
    }
}

/// <param name="ProviderTitle">Null when the provider is not installed: the method is then never offered.</param>
/// <param name="SettingsPath">The admin page where its prices are set, when the provider has one.</param>
public sealed record ShippingMethodDto(Guid Id, string Name, string Provider, decimal? FreeOver, bool Active, int Position, string? ProviderTitle = null, string? SettingsPath = null)
{
    public IReadOnlyList<string> Countries { get; init; } = [];
    public IReadOnlyList<Guid> ZoneIds { get; init; } = [];
    public int? MinWeightGrams { get; init; }
    public int? MaxWeightGrams { get; init; }
    public decimal? MinGoodsValue { get; init; }
    public decimal? MaxGoodsValue { get; init; }
    public Guid? CustomerGroupId { get; init; }
    public IReadOnlyList<DiscountTargetDto> ExcludedProducts { get; init; } = [];
    public IReadOnlyList<DiscountTargetDto> ExcludedCategories { get; init; } = [];
    public string? OptionGroup { get; init; }

    /// <summary>Everything needed to save the method again unchanged, for changing one thing.</summary>
    public ShippingMethodInput ToInput() => new()
    {
        Name = Name, Provider = Provider, FreeOver = FreeOver, Active = Active, Position = Position, Countries = Countries.ToList(), ZoneIds = ZoneIds.ToList(),
        MinWeightGrams = MinWeightGrams, MaxWeightGrams = MaxWeightGrams, MinGoodsValue = MinGoodsValue, MaxGoodsValue = MaxGoodsValue,
        CustomerGroupId = CustomerGroupId, ExcludedProductIds = ExcludedProducts.Select(p => p.Id).ToList(),
        ExcludedCategoryIds = ExcludedCategories.Select(c => c.Id).ToList(), OptionGroup = OptionGroup,
    };
}

/// <summary>A shipping method a basket can use for a destination, with what it would cost.</summary>
public sealed record ShippingOptionDto(Guid Id, string Name, decimal Price);

internal static class ShippingPricing
{
    /// <summary>The parcel a basket makes: each line with its product's weight, and the total. A product with no weight set counts as nothing.</summary>
    public static async Task<ShippingParcel> ParcelAsync(PiranhaCommerceDbContext db, Guid methodId, string countryCode, string? postalCode,
        IReadOnlyCollection<(Guid ProductId, int Quantity)> lines, string currency, CancellationToken ct)
    {
        var ids = lines.Select(l => l.ProductId).ToList();
        var weights = (await db.Set<ProductListing>().AsNoTracking().Where(l => ids.Contains(l.ProductId) && l.WeightGrams != null)
            .Select(l => new { l.ProductId, l.WeightGrams }).ToListAsync(ct)).ToDictionary(x => x.ProductId, x => x.WeightGrams);
        var parcelLines = lines.Select(l => new ShippingParcelLine(l.ProductId, l.Quantity, weights.GetValueOrDefault(l.ProductId))).ToList();
        return new ShippingParcel(methodId, countryCode.Trim().ToUpperInvariant(), string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim(),
            parcelLines.Sum(l => (long)l.Quantity * (l.WeightGrams ?? 0)), parcelLines, currency.ToUpperInvariant());
    }
}

public sealed class TaxClassInput
{
    [Required, StringLength(50, MinimumLength = 1)] public string Name { get; set; } = "";

    /// <summary>Make this the default class. A default cannot be turned off here: make another class the default instead.</summary>
    public bool IsDefault { get; set; }
}

public sealed record TaxClassDto(Guid Id, string Name, bool IsDefault);

/// <summary>One line of the tax summary: how much tax at which named rate.</summary>
public sealed record TaxLineDto(string Name, decimal Rate, decimal Amount);

public sealed class QuoteInput
{
    public Guid? ShippingMethodId { get; set; }
    [Required, RegularExpression("^[A-Za-z]{2}$")] public string CountryCode { get; set; } = "";

    /// <summary>The delivery postcode, when known: it decides the zone for a method priced by zone (the Highlands, say). Without it the country as a whole is used.</summary>
    [StringLength(20)] public string? PostalCode { get; set; }
}

/// <param name="TaxName">The rate name when everything taxed shares one, "Tax" when rates are mixed, null when nothing is taxed.</param>
/// <param name="TaxRate">The shared rate, or 0 when rates are mixed or nothing is taxed. See <paramref name="Taxes"/> for the detail.</param>
/// <param name="DiscountTotal">What the promo code takes off the goods (0 when none applies). Total = Subtotal - DiscountTotal + ShippingTotal + TaxTotal.</param>
/// <param name="VoucherApplied">How much of the total a gift voucher on the basket would pay (a way of paying: it never changes the price or the tax). AmountDue is what is left.</param>
/// <param name="PromotionProblem">Set when the basket holds a code that cannot be used right now. The quote then ignores it, and checkout would refuse.</param>
public sealed record QuoteDto(
    string Currency, decimal Subtotal, decimal ShippingTotal, string? TaxName, decimal TaxRate, decimal TaxTotal, decimal Total,
    IReadOnlyList<TaxLineDto> Taxes, decimal DiscountTotal = 0m, string? PromotionCode = null, string? PromotionProblem = null,
    decimal VoucherApplied = 0m, decimal AmountDue = 0m, string? VoucherLast4 = null, string? VoucherProblem = null,
    IReadOnlyList<QuoteLineDto>? Lines = null, decimal ShippingTax = 0m, IReadOnlyList<AppliedDiscountDto>? Discounts = null);

/// <summary>One basket line as it will be charged: the goods after its share of any discount, its tax, and the two added together, so a shop can show tax-inclusive line prices.</summary>
public sealed record QuoteLineDto(
    Guid ProductId, string Name, int Quantity, decimal UnitPrice, decimal LineTotal, decimal DiscountAmount, string? TaxName, decimal TaxRate, decimal TaxAmount, decimal LineTotalIncludingTax);

/// <summary>The one place totals are worked out, used by the quote and by checkout so they can never disagree.</summary>
public static class OrderPricing
{
    /// <param name="price">What the method's provider charges for this parcel.</param>
    public static decimal ShippingFor(ShippingMethod? method, decimal subtotal, decimal? price = null)
        => method is null ? 0m : method.FreeOver is { } free && subtotal >= free ? 0m : price ?? 0m;

    /// <summary>
    /// What the buyer pays for the goods after every discount: the figure shipping is priced on (rates by basket value, "free over").
    /// Worked out exactly as <see cref="Price"/> does, so a provider is asked about the same amount the order then shows.
    /// </summary>
    public static decimal GoodsAfterDiscount(IReadOnlyList<decimal> lineTotals, decimal discount, IReadOnlyList<decimal>? ruleShares = null)
    {
        var first = ruleShares ?? new decimal[lineTotals.Count];
        var promo = PromotionRules.Allocate(lineTotals.Select((l, i) => l - first[i]).ToList(), discount);
        return lineTotals.Sum() - first.Sum() - promo.Sum();
    }

    /// <summary>
    /// The money figures before tax, worked out in one place so the quote and checkout can never disagree: the discount is shared
    /// across the lines, and shipping is priced on the goods AFTER the discount (so "free over 50" means what the shopper actually
    /// pays for goods). The discount never reduces shipping directly.
    /// </summary>
    /// <param name="discount">What the promo code takes off the goods; limited here to the goods total.</param>
    public static PricedSale Price(
        IReadOnlyList<decimal> lineTotals, decimal discount, ShippingMethod? method,
        decimal? shippingPrice = null, IReadOnlyList<decimal>? ruleShares = null, bool freeShipping = false)
    {
        // Discount rules come off first (already shared across the lines); the promo code then takes its share of what is left.
        var first = ruleShares ?? new decimal[lineTotals.Count];
        var promo = PromotionRules.Allocate(lineTotals.Select((l, i) => l - first[i]).ToList(), discount);
        var shares = lineTotals.Select((_, i) => first[i] + promo[i]).ToList();
        var goodsAfterDiscount = lineTotals.Sum() - shares.Sum();
        var shipping = freeShipping ? 0m : ShippingFor(method, goodsAfterDiscount, shippingPrice);
        return new PricedSale(lineTotals.Select((l, i) => l - shares[i]).ToList(), shipping, shares);
    }

    /// <summary>
    /// The totals once the tax provider has answered. Tax is charged per line on its discounted price, and on shipping, each rounded
    /// to the penny on its own (the way an invoice adds up).
    /// </summary>
    public static TaxCalculation Total(PricedSale sale, TaxResult result)
    {
        var tax = result.Lines.Sum(l => l.Amount) + result.Shipping.Amount;
        var breakdown = result.Lines.Append(result.Shipping).Where(t => t.Name is not null)
            .GroupBy(t => (Name: t.Name!, t.Rate))
            .Select(g => new TaxLineDto(g.Key.Name, g.Key.Rate, g.Sum(t => t.Amount)))
            .OrderByDescending(t => t.Rate).ThenBy(t => t.Name).ToList();
        var (name, rate) = breakdown.Count switch { 0 => ((string?)null, 0m), 1 => (breakdown[0].Name, breakdown[0].Rate), _ => ("Tax", 0m) };
        return new TaxCalculation(result.Lines, result.Shipping, tax, sale.LineAmounts.Sum() + sale.Shipping + tax, name, rate, breakdown,
            sale.Shipping, sale.LineDiscounts.Sum(), sale.LineDiscounts);
    }

    /// <summary>A price with tax added at a rate, rounded to the penny (for showing a unit price; charges come from the tax provider).</summary>
    public static decimal IncludingTax(decimal price, decimal ratePercent) => price + Math.Round(price * ratePercent / 100m, 2, MidpointRounding.AwayFromZero);
}

/// <param name="LineAmounts">Each line after its share of the discounts.</param>
/// <param name="LineDiscounts">What the discounts took off each line.</param>
public sealed record PricedSale(IReadOnlyList<decimal> LineAmounts, decimal Shipping, IReadOnlyList<decimal> LineDiscounts);

/// <param name="Lines">Tax per line, in the order the lines were given.</param>
public sealed record TaxCalculation(
    IReadOnlyList<TaxedAmount> Lines, TaxedAmount Shipping, decimal Tax, decimal Total, string? SummaryName, decimal SummaryRate,
    IReadOnlyList<TaxLineDto> Breakdown, decimal ShippingTotal, decimal Discount, IReadOnlyList<decimal> LineDiscounts);

internal static class TaxLookup
{
    public static async Task<Guid> DefaultClassAsync(PiranhaCommerceDbContext db, CancellationToken ct)
    {
        var def = await db.Set<TaxClass>().AsNoTracking().Where(c => c.IsDefault).OrderBy(c => c.Id).Select(c => c.Id).FirstOrDefaultAsync(ct);
        return def == Guid.Empty ? TaxClasses.StandardId : def;
    }

    /// <summary>The tax class set on each product's online listing (missing or null: the default class).</summary>
    public static async Task<Dictionary<Guid, Guid?>> ClassesAsync(PiranhaCommerceDbContext db, IReadOnlyCollection<Guid> productIds, CancellationToken ct)
        => (await db.Set<ProductListing>().AsNoTracking().Where(l => productIds.Contains(l.ProductId))
            .Select(l => new { l.ProductId, l.TaxClassId }).ToListAsync(ct)).ToDictionary(l => l.ProductId, l => l.TaxClassId);

    /// <summary>
    /// The question for the tax provider. Its lines are ordered by product; <paramref name="order"/> says which of the given lines each one is,
    /// so the answer can be put back.
    /// </summary>
    public static async Task<(TaxRequest Request, int[] Order)> RequestAsync(PiranhaCommerceDbContext db, string countryCode, string? postalCode, string currency,
        Guid? customerId, IReadOnlyList<(Guid ProductId, int Quantity)> lines, PricedSale sale, CancellationToken ct)
    {
        var def = await DefaultClassAsync(db, ct);
        var classes = await ClassesAsync(db, lines.Select(l => l.ProductId).ToList(), ct);
        var order = Enumerable.Range(0, lines.Count).OrderBy(i => lines[i].ProductId).ToArray();
        var request = new TaxRequest(countryCode.Trim().ToUpperInvariant(), string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim(), currency.ToUpperInvariant(), customerId,
            order.Select(i => new TaxRequestLine(lines[i].ProductId, lines[i].Quantity, classes.GetValueOrDefault(lines[i].ProductId) ?? def, sale.LineAmounts[i])).ToList(),
            sale.Shipping, def);
        return (request, order);
    }

    /// <summary>The provider's answer with its lines back in the order the sale has them.</summary>
    public static TaxResult Restore(TaxResult result, int[] order)
    {
        var lines = new TaxedAmount[order.Length];
        for (var i = 0; i < order.Length; i++) lines[order[i]] = result.Lines[i];
        return result with { Lines = lines };
    }
}

public interface IShippingService
{
    Task<IReadOnlyList<ShippingMethodDto>> ListAsync(bool activeOnly, CancellationToken ct = default);

    /// <summary>The installed providers a method can use.</summary>
    IReadOnlyList<ShippingProviderDto> ListProviders();

    /// <summary>Validation error when the provider is not installed.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<ShippingMethodDto> CreateAsync(ShippingMethodInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<ShippingMethodDto?> UpdateAsync(Guid id, ShippingMethodInput input, CancellationToken ct = default);
    /// <summary>Orders keep their own copy of the method name and price, so deleting is always safe. The provider's own settings for it go too.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}

internal sealed class ShippingService(PiranhaCommerceDbContext db, IEnumerable<IShippingRateProvider> providers) : IShippingService
{
    public async Task<IReadOnlyList<ShippingMethodDto>> ListAsync(bool activeOnly, CancellationToken ct = default)
    {
        var methods = await db.Set<ShippingMethod>().AsNoTracking().Where(m => !activeOnly || m.Active)
            .OrderBy(m => m.Position).ThenBy(m => m.Name).ThenBy(m => m.Id).ToListAsync(ct);
        return await ToDtosAsync(methods, ct);
    }

    public IReadOnlyList<ShippingProviderDto> ListProviders() => providers.Select(p => new ShippingProviderDto(p.Key, p.Title)).ToList();

    public async Task<ShippingMethodDto> CreateAsync(ShippingMethodInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        await CheckAsync(input, ct);
        var m = new ShippingMethod { Name = input.Name.Trim() };
        Apply(m, input);
        db.Add(m);
        SetRules(m.Id, input);
        await db.SaveChangesAsync(ct);
        return (await ToDtosAsync([m], ct))[0];
    }

    public async Task<ShippingMethodDto?> UpdateAsync(Guid id, ShippingMethodInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var m = await db.Set<ShippingMethod>().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (m is null) return null;
        await CheckAsync(input, ct);
        Apply(m, input);
        m.UpdatedUtc = DateTimeOffset.UtcNow;
        // Only what changed is removed or added, in the same save as the method, so the audit log shows real changes and a failed
        // save leaves the method as it was (never with its limits gone).
        var countries = input.Countries.Select(c => c.Trim().ToUpperInvariant()).ToHashSet();
        await SyncAsync(db.Set<ShippingMethodCountry>().Where(x => x.MethodId == id), x => x.CountryCode, countries, c => new ShippingMethodCountry { MethodId = id, CountryCode = c }, ct);
        await SyncAsync(db.Set<ShippingMethodZone>().Where(x => x.MethodId == id), x => x.ZoneId, input.ZoneIds.ToHashSet(), z => new ShippingMethodZone { MethodId = id, ZoneId = z }, ct);
        await SyncAsync(db.Set<ShippingMethodExcludedProduct>().Where(x => x.MethodId == id), x => x.ProductId, input.ExcludedProductIds.ToHashSet(),
            p => new ShippingMethodExcludedProduct { MethodId = id, ProductId = p }, ct);
        await SyncAsync(db.Set<ShippingMethodExcludedCategory>().Where(x => x.MethodId == id), x => x.CategoryId, input.ExcludedCategoryIds.ToHashSet(),
            c => new ShippingMethodExcludedCategory { MethodId = id, CategoryId = c }, ct);
        await db.SaveChangesAsync(ct);
        return (await ToDtosAsync([m], ct))[0];
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        => await db.DeleteTrackedAsync<ShippingMethod>(m => m.Id == id, ct) > 0;

    private void Apply(ShippingMethod m, ShippingMethodInput i)
    {
        m.Name = i.Name.Trim(); m.FreeOver = i.FreeOver; m.Active = i.Active; m.Position = i.Position;
        m.MinWeightGrams = i.MinWeightGrams; m.MaxWeightGrams = i.MaxWeightGrams; m.MinGoodsValue = i.MinGoodsValue; m.MaxGoodsValue = i.MaxGoodsValue;
        m.CustomerGroupId = i.CustomerGroupId;
        m.OptionGroup = string.IsNullOrWhiteSpace(i.OptionGroup) ? null : i.OptionGroup.Trim();
        // Left out on an update: the method keeps its provider. Left out on a new method: the only one installed, else "manual".
        var key = i.Provider?.Trim();
        if (string.IsNullOrEmpty(key))
        {
            if (db.Entry(m).State != EntityState.Detached) return;
            key = providers.Count() == 1 ? providers.First().Key : "manual";
        }
        m.Provider = ShippingProviders.Find(providers, key)?.Key
                     ?? throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.Provider), "That shipping provider is not installed.");
    }

    /// <summary>Marks the rows not wanted any more for removal and the new ones for adding; nothing is saved here.</summary>
    private async Task SyncAsync<TRow, TKey>(IQueryable<TRow> current, Func<TRow, TKey> key, HashSet<TKey> wanted, Func<TKey, TRow> make, CancellationToken ct)
        where TRow : class where TKey : notnull
    {
        var rows = await current.ToListAsync(ct);
        db.RemoveRange(rows.Where(r => !wanted.Contains(key(r))));
        var have = rows.Select(key).ToHashSet();
        foreach (var k in wanted.Where(k => !have.Contains(k))) db.Add(make(k));
    }

    private void SetRules(Guid id, ShippingMethodInput i)
    {
        foreach (var c in i.Countries.Select(c => c.Trim().ToUpperInvariant()).Distinct()) db.Add(new ShippingMethodCountry { MethodId = id, CountryCode = c });
        foreach (var z in i.ZoneIds.Distinct()) db.Add(new ShippingMethodZone { MethodId = id, ZoneId = z });
        foreach (var p in i.ExcludedProductIds.Distinct()) db.Add(new ShippingMethodExcludedProduct { MethodId = id, ProductId = p });
        foreach (var c in i.ExcludedCategoryIds.Distinct()) db.Add(new ShippingMethodExcludedCategory { MethodId = id, CategoryId = c });
    }

    /// <summary>Everything the rules name must exist.</summary>
    private async Task CheckAsync(ShippingMethodInput i, CancellationToken ct)
    {
        var zones = i.ZoneIds.Distinct().ToList();
        if (zones.Count > 0 && await db.Set<ShippingZone>().CountAsync(z => zones.Contains(z.Id), ct) != zones.Count)
            throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.ZoneIds), "One of the shipping zones does not exist.");
        var products = i.ExcludedProductIds.Distinct().ToList();
        if (products.Count > 0 && await db.Set<PiranhaCommerce.Catalog.Product>().CountAsync(p => products.Contains(p.Id), ct) != products.Count)
            throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.ExcludedProductIds), "One of the products does not exist.");
        var categories = i.ExcludedCategoryIds.Distinct().ToList();
        if (categories.Count > 0 && await db.Set<PiranhaCommerce.Catalog.Category>().CountAsync(c => categories.Contains(c.Id), ct) != categories.Count)
            throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.ExcludedCategoryIds), "One of the categories does not exist.");
        if (i.CustomerGroupId is { } g && !await db.Set<PiranhaCommerce.Customers.CustomerGroup>().AnyAsync(x => x.Id == g, ct))
            throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.CustomerGroupId), "That customer group does not exist.");
    }

    private async Task<IReadOnlyList<ShippingMethodDto>> ToDtosAsync(IReadOnlyList<ShippingMethod> methods, CancellationToken ct)
    {
        var ids = methods.Select(m => m.Id).ToList();
        var countries = await db.Set<ShippingMethodCountry>().AsNoTracking().Where(x => ids.Contains(x.MethodId)).ToListAsync(ct);
        var zones = await db.Set<ShippingMethodZone>().AsNoTracking().Where(x => ids.Contains(x.MethodId)).ToListAsync(ct);
        var products = await (from x in db.Set<ShippingMethodExcludedProduct>().AsNoTracking()
                              join p in db.Set<PiranhaCommerce.Catalog.Product>().AsNoTracking() on x.ProductId equals p.Id
                              where ids.Contains(x.MethodId)
                              select new { x.MethodId, p.Id, p.Name, p.Sku }).ToListAsync(ct);
        var categories = await (from x in db.Set<ShippingMethodExcludedCategory>().AsNoTracking()
                                join c in db.Set<PiranhaCommerce.Catalog.Category>().AsNoTracking() on x.CategoryId equals c.Id
                                where ids.Contains(x.MethodId)
                                select new { x.MethodId, c.Id, c.Name }).ToListAsync(ct);
        return methods.Select(m =>
        {
            var provider = ShippingProviders.Find(providers, m.Provider);
            return new ShippingMethodDto(m.Id, m.Name, m.Provider, m.FreeOver, m.Active, m.Position, provider?.Title, provider?.SettingsPath(m.Id))
            {
                Countries = countries.Where(c => c.MethodId == m.Id).Select(c => c.CountryCode).Order(StringComparer.Ordinal).ToList(),
                ZoneIds = zones.Where(z => z.MethodId == m.Id).Select(z => z.ZoneId).ToList(),
                MinWeightGrams = m.MinWeightGrams, MaxWeightGrams = m.MaxWeightGrams, MinGoodsValue = m.MinGoodsValue, MaxGoodsValue = m.MaxGoodsValue,
                CustomerGroupId = m.CustomerGroupId,
                ExcludedProducts = products.Where(p => p.MethodId == m.Id).OrderBy(p => p.Name).Select(p => new DiscountTargetDto(p.Id, p.Name, p.Sku)).ToList(),
                ExcludedCategories = categories.Where(c => c.MethodId == m.Id).OrderBy(c => c.Name).Select(c => new DiscountTargetDto(c.Id, c.Name)).ToList(),
                OptionGroup = m.OptionGroup,
            };
        }).ToList();
    }
}

/// <summary>Something that refers to tax classes (a provider's rates, say), so a class it uses is not deleted.</summary>
public interface ITaxClassUsage
{
    Task<bool> IsUsedAsync(Guid taxClassId, CancellationToken ct = default);
}

public interface ITaxClassService
{
    Task<IReadOnlyList<TaxClassDto>> ListClassesAsync(CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxClassDto> CreateClassAsync(TaxClassInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxClassDto?> UpdateClassAsync(Guid id, TaxClassInput input, CancellationToken ct = default);
    /// <summary>Conflict when it is the default class or any rule or product still uses it. False when not found.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteClassAsync(Guid id, CancellationToken ct = default);
}

internal sealed class TaxClassService(PiranhaCommerceDbContext db, IEnumerable<ITaxClassUsage> usages) : ITaxClassService
{
    public async Task<IReadOnlyList<TaxClassDto>> ListClassesAsync(CancellationToken ct = default)
        => await db.Set<TaxClass>().AsNoTracking().OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name).ThenBy(c => c.Id)
            .Select(c => new TaxClassDto(c.Id, c.Name, c.IsDefault)).ToListAsync(ct);

    public async Task<TaxClassDto> CreateClassAsync(TaxClassInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var c = new TaxClass { Name = input.Name.Trim(), IsDefault = false };
        db.Add(c);
        await SaveClassAsync(ct);
        if (input.IsDefault) await MakeDefaultAsync(c.Id, ct);
        return new TaxClassDto(c.Id, c.Name, input.IsDefault);
    }

    public async Task<TaxClassDto?> UpdateClassAsync(Guid id, TaxClassInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var c = await db.Set<TaxClass>().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return null;
        if (c.IsDefault && !input.IsDefault)
            throw new PiranhaCommerceConflictException("A store always has a default tax class. Make another class the default instead.");
        c.Name = input.Name.Trim();
        c.UpdatedUtc = DateTimeOffset.UtcNow;
        await SaveClassAsync(ct);
        if (input.IsDefault && !c.IsDefault) await MakeDefaultAsync(id, ct);
        return new TaxClassDto(c.Id, c.Name, input.IsDefault || c.IsDefault);
    }

    public async Task<bool> DeleteClassAsync(Guid id, CancellationToken ct = default)
    {
        var c = await db.Set<TaxClass>().AsNoTracking().Where(x => x.Id == id).Select(x => new { x.IsDefault }).FirstOrDefaultAsync(ct);
        if (c is null) return false;
        if (c.IsDefault) throw new PiranhaCommerceConflictException("The default tax class cannot be deleted. Make another class the default first.");
        var used = await db.Set<ProductListing>().AnyAsync(l => l.TaxClassId == id, ct);
        foreach (var usage in usages) used = used || await usage.IsUsedAsync(id, ct);
        if (used)
            throw new PiranhaCommerceConflictException("This tax class is still used by tax rules or products. Remove or move them first.");
        try { return await db.DeleteTrackedAsync<TaxClass>(x => x.Id == id, ct) > 0; }
        catch (DbUpdateException) { throw new PiranhaCommerceConflictException("This tax class is still used by tax rules or products. Remove or move them first."); }
    }

    /// <summary>Atomic: afterwards exactly this class is the default.</summary>
    private async Task MakeDefaultAsync(Guid id, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteInTransactionAsync(
            async token =>
            {
                await db.UpdateTrackedAsync<TaxClass>(c => c.Id != id && c.IsDefault, c => c.IsDefault = false, token);
                await db.UpdateTrackedAsync<TaxClass>(c => c.Id == id, c => c.IsDefault = true, token);
                return true;
            },
            async token => await db.Set<TaxClass>().AsNoTracking().AnyAsync(c => c.Id == id && c.IsDefault, token),
            ct);
    }

    private async Task SaveClassAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceValidationException(nameof(TaxClassInput.Name), "A tax class with that name already exists.");
        }
    }
}
