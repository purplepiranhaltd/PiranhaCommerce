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
/// A kind of goods taxed alike (Standard, Reduced, Zero ...). Each product has one (the default class when none is chosen) and
/// each <see cref="TaxRule"/> belongs to one, so the same country can charge different rates on different goods.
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
    /// <summary>The "Standard" class every store starts with (and every tax rule created before classes existed belongs to).</summary>
    public static readonly Guid StandardId = new("00000000-0000-0000-0000-0000000000a1");
}

/// <summary>
/// Tax charged on top of the price (prices are tax-exclusive) for one <see cref="TaxClass"/>, by the country the order ships to.
/// <see cref="CountryCode"/> "*" is the fallback for countries without a rule of their own for that class. A class with no rule
/// for the country (and no fallback) is not taxed there.
/// </summary>
[Audited]
public class TaxRule : AuditableEntity
{
    public const string Fallback = "*";

    public Guid TaxClassId { get; set; } = TaxClasses.StandardId;
    public required string CountryCode { get; set; }
    public required string Name { get; set; }
    /// <summary>Percent, e.g. 20 for 20%.</summary>
    public decimal Rate { get; set; }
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

public sealed class TaxRuleInput
{
    /// <summary>The class the rule is for. Empty means the default class.</summary>
    public Guid? TaxClassId { get; set; }
    [Required, RegularExpression(@"^(\*|[A-Za-z]{2})$", ErrorMessage = "Use a two-letter country code such as GB, or * for every other country.")]
    public string CountryCode { get; set; } = "";
    [Required, StringLength(50, MinimumLength = 1)] public string Name { get; set; } = "";
    [Range(0, 100)] public decimal Rate { get; set; }
}

public sealed record TaxRuleDto(Guid Id, string CountryCode, string Name, decimal Rate, Guid TaxClassId, string? TaxClassName);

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
    /// Worked out exactly as <see cref="Calculate"/> does, so a provider is asked about the same amount the order then shows.
    /// </summary>
    public static decimal GoodsAfterDiscount(IReadOnlyList<decimal> lineTotals, decimal discount, IReadOnlyList<decimal>? ruleShares = null)
    {
        var first = ruleShares ?? new decimal[lineTotals.Count];
        var promo = PromotionRules.Allocate(lineTotals.Select((l, i) => l - first[i]).ToList(), discount);
        return lineTotals.Sum() - first.Sum() - promo.Sum();
    }

    /// <summary>
    /// Every money figure of an order, worked out in one place so the quote and checkout can never disagree:
    /// the discount is shared across the lines, shipping is priced on the goods AFTER the discount (so "free over 50" means what the
    /// shopper actually pays for goods), then tax is charged per line on its discounted price, and on shipping, each rounded to the
    /// penny on its own (the way an invoice adds up). The discount never reduces shipping or tax directly.
    /// </summary>
    /// <param name="lines">Each line's total and its product's tax class (null means the default class).</param>
    /// <param name="discount">What the promo code takes off the goods; limited here to the goods total.</param>
    public static TaxCalculation Calculate(
        IReadOnlyList<(decimal LineTotal, Guid? TaxClassId)> lines, decimal discount, ShippingMethod? method,
        IReadOnlyList<TaxRule> rules, Guid defaultClassId, string countryCode, decimal? shippingPrice = null,
        IReadOnlyList<decimal>? ruleShares = null, bool freeShipping = false)
    {
        static decimal Round(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
        TaxedAmount Apply(decimal net, Guid classId)
        {
            var rule = RuleFor(rules, classId, countryCode);
            return rule is null ? new TaxedAmount(0m, null, 0m) : new TaxedAmount(Round(net * rule.Rate / 100m), rule.Name, rule.Rate);
        }

        // Discount rules come off first (already shared across the lines); the promo code then takes its share of what is left.
        var first = ruleShares ?? new decimal[lines.Count];
        var promo = PromotionRules.Allocate(lines.Select((l, i) => l.LineTotal - first[i]).ToList(), discount);
        var shares = first.Select((s, i) => s + promo[i]).ToArray();
        var goodsAfterDiscount = lines.Sum(l => l.LineTotal) - shares.Sum();
        var shipping = freeShipping ? 0m : ShippingFor(method, goodsAfterDiscount, shippingPrice);

        var perLine = lines.Select((l, i) => Apply(l.LineTotal - shares[i], l.TaxClassId ?? defaultClassId)).ToList();
        var forShipping = Apply(shipping, defaultClassId);
        var tax = perLine.Sum(l => l.Amount) + forShipping.Amount;

        var breakdown = perLine.Append(forShipping).Where(t => t.Name is not null)
            .GroupBy(t => (Name: t.Name!, t.Rate))
            .Select(g => new TaxLineDto(g.Key.Name, g.Key.Rate, g.Sum(t => t.Amount)))
            .OrderByDescending(t => t.Rate).ThenBy(t => t.Name).ToList();
        var (name, rate) = breakdown.Count switch { 0 => ((string?)null, 0m), 1 => (breakdown[0].Name, breakdown[0].Rate), _ => ("Tax", 0m) };
        return new TaxCalculation(perLine, forShipping, tax, goodsAfterDiscount + shipping + tax, name, rate, breakdown, shipping, shares.Sum(), shares);
    }

    /// <summary>A price with tax added at a rate, rounded to the penny (for showing a unit price; charges are worked out per line by <see cref="Calculate"/>).</summary>
    public static decimal IncludingTax(decimal price, decimal ratePercent) => price + Math.Round(price * ratePercent / 100m, 2, MidpointRounding.AwayFromZero);

    /// <summary>The class's rule for the country, else its fallback rule, else none (not taxed).</summary>
    public static TaxRule? RuleFor(IEnumerable<TaxRule> rules, Guid taxClassId, string countryCode)
    {
        var list = rules.Where(r => r.TaxClassId == taxClassId).ToList();
        return list.FirstOrDefault(r => string.Equals(r.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase))
               ?? list.FirstOrDefault(r => r.CountryCode == TaxRule.Fallback);
    }
}

public sealed record TaxedAmount(decimal Amount, string? Name, decimal Rate);

/// <param name="Lines">Tax per line, in the order the lines were given.</param>
public sealed record TaxCalculation(
    IReadOnlyList<TaxedAmount> Lines, TaxedAmount Shipping, decimal Tax, decimal Total, string? SummaryName, decimal SummaryRate,
    IReadOnlyList<TaxLineDto> Breakdown, decimal ShippingTotal, decimal Discount, IReadOnlyList<decimal> LineDiscounts);

internal static class TaxLookup
{
    public static async Task<(List<TaxRule> Rules, Guid DefaultClassId)> LoadAsync(PiranhaCommerceDbContext db, CancellationToken ct)
    {
        var rules = await db.Set<TaxRule>().AsNoTracking().ToListAsync(ct);
        var def = await db.Set<TaxClass>().AsNoTracking().Where(c => c.IsDefault).OrderBy(c => c.Id).Select(c => c.Id).FirstOrDefaultAsync(ct);
        return (rules, def == Guid.Empty ? TaxClasses.StandardId : def);
    }

    /// <summary>The tax class set on each product's online listing (missing or null: the default class).</summary>
    public static async Task<Dictionary<Guid, Guid?>> ClassesAsync(PiranhaCommerceDbContext db, IReadOnlyCollection<Guid> productIds, CancellationToken ct)
        => (await db.Set<ProductListing>().AsNoTracking().Where(l => productIds.Contains(l.ProductId))
            .Select(l => new { l.ProductId, l.TaxClassId }).ToListAsync(ct)).ToDictionary(l => l.ProductId, l => l.TaxClassId);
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

public interface ITaxService
{
    Task<IReadOnlyList<TaxClassDto>> ListClassesAsync(CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxClassDto> CreateClassAsync(TaxClassInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxClassDto?> UpdateClassAsync(Guid id, TaxClassInput input, CancellationToken ct = default);
    /// <summary>Conflict when it is the default class or any rule or product still uses it. False when not found.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteClassAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<TaxRuleDto>> ListAsync(CancellationToken ct = default);
    /// <summary>Validation error when the class already has a rule for that country.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxRuleDto> CreateAsync(TaxRuleInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxRuleDto?> UpdateAsync(Guid id, TaxRuleInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}

internal sealed class TaxService(PiranhaCommerceDbContext db) : ITaxService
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
        if (await db.Set<TaxRule>().AnyAsync(r => r.TaxClassId == id, ct) || await db.Set<ProductListing>().AnyAsync(l => l.TaxClassId == id, ct))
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

    public async Task<IReadOnlyList<TaxRuleDto>> ListAsync(CancellationToken ct = default)
    {
        var names = await db.Set<TaxClass>().AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var rules = await db.Set<TaxRule>().AsNoTracking().OrderBy(r => r.CountryCode).ThenBy(r => r.Name).ToListAsync(ct);
        return rules.Select(r => ToDto(r, names.GetValueOrDefault(r.TaxClassId)))
            .OrderBy(r => r.TaxClassName).ThenBy(r => r.CountryCode).ToList();
    }

    public async Task<TaxRuleDto> CreateAsync(TaxRuleInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var classId = await ResolveClassAsync(input.TaxClassId, ct);
        var rule = new TaxRule { TaxClassId = classId, CountryCode = Normalize(input.CountryCode), Name = input.Name.Trim(), Rate = input.Rate };
        db.Add(rule);
        await SaveUniqueAsync(ct);
        return ToDto(rule, await ClassNameAsync(classId, ct));
    }

    public async Task<TaxRuleDto?> UpdateAsync(Guid id, TaxRuleInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var rule = await db.Set<TaxRule>().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule is null) return null;
        rule.TaxClassId = await ResolveClassAsync(input.TaxClassId, ct);
        rule.CountryCode = Normalize(input.CountryCode); rule.Name = input.Name.Trim(); rule.Rate = input.Rate;
        rule.UpdatedUtc = DateTimeOffset.UtcNow;
        await SaveUniqueAsync(ct);
        return ToDto(rule, await ClassNameAsync(rule.TaxClassId, ct));
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        => await db.DeleteTrackedAsync<TaxRule>(r => r.Id == id, ct) > 0;

    /// <summary>A given class must exist; none means the default class.</summary>
    private async Task<Guid> ResolveClassAsync(Guid? requested, CancellationToken ct)
    {
        if (requested is { } id)
        {
            if (!await db.Set<TaxClass>().AnyAsync(c => c.Id == id, ct))
                throw new PiranhaCommerceValidationException(nameof(TaxRuleInput.TaxClassId), "That tax class does not exist.");
            return id;
        }
        return (await TaxLookup.LoadAsync(db, ct)).DefaultClassId;
    }

    private Task<string?> ClassNameAsync(Guid id, CancellationToken ct)
        => db.Set<TaxClass>().AsNoTracking().Where(c => c.Id == id).Select(c => (string?)c.Name).FirstOrDefaultAsync(ct);

    private async Task SaveUniqueAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceValidationException(nameof(TaxRuleInput.CountryCode), "That tax class already has a rule for that country.");
        }
    }

    private static string Normalize(string code) => code == TaxRule.Fallback ? code : code.Trim().ToUpperInvariant();
    private static TaxRuleDto ToDto(TaxRule r, string? className) => new(r.Id, r.CountryCode, r.Name, r.Rate, r.TaxClassId, className);
}
