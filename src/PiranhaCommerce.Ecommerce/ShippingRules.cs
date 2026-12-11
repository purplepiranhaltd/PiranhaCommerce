using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A country a shipping method is limited to. A method with no countries and no zones goes everywhere its provider prices.</summary>
[Audited]
public class ShippingMethodCountry
{
    public Guid MethodId { get; set; }
    /// <summary>Two letters, upper case.</summary>
    public required string CountryCode { get; set; }
}

/// <summary>A shipping zone a shipping method is limited to (with <see cref="ShippingMethodCountry"/>: the method goes to any of them).</summary>
[Audited]
public class ShippingMethodZone
{
    public Guid MethodId { get; set; }
    public Guid ZoneId { get; set; }
}

/// <summary>A product that stops a shipping method being offered when it is in the basket (a sofa that cannot go by post, say).</summary>
[Audited]
public class ShippingMethodExcludedProduct
{
    public Guid MethodId { get; set; }
    public Guid ProductId { get; set; }
}

/// <summary>A category (with its sub-categories) whose products stop a shipping method being offered when one is in the basket.</summary>
[Audited]
public class ShippingMethodExcludedCategory
{
    public Guid MethodId { get; set; }
    public Guid CategoryId { get; set; }
}

/// <summary>What the shop's own rules for a method look at: the destination, the parcel, the goods and who is buying.</summary>
/// <param name="GoodsValue">The goods after discounts. Null skips the value limits (a first check made before the discounts are known).</param>
/// <param name="ProductIds">What is in the basket.</param>
internal sealed record ShippingRuleContext(string CountryCode, string? PostalCode, long WeightGrams, decimal? GoodsValue, Guid? CustomerId, IReadOnlyCollection<Guid> ProductIds);

/// <summary>
/// The shop's own rules for when a shipping method is offered, the same for every provider: destination, weight, basket value, customer group
/// and goods it cannot carry. They are checked before a provider is asked, so a carrier is never called for a method the shop would not offer,
/// and again at checkout, so a method hidden from the options cannot be chosen through the API either.
/// </summary>
internal static class ShippingRules
{
    /// <summary>The ids of the methods the rules allow for this basket and destination.</summary>
    public static async Task<HashSet<Guid>> AllowedAsync(PiranhaCommerceDbContext db, IReadOnlyCollection<ShippingMethod> methods, ShippingRuleContext ctx, CancellationToken ct)
    {
        var ids = methods.Select(m => m.Id).ToList();
        var countries = await db.Set<ShippingMethodCountry>().AsNoTracking().Where(c => ids.Contains(c.MethodId)).ToListAsync(ct);
        var zones = await db.Set<ShippingMethodZone>().AsNoTracking().Where(z => ids.Contains(z.MethodId)).ToListAsync(ct);
        var products = await db.Set<ShippingMethodExcludedProduct>().AsNoTracking().Where(p => ids.Contains(p.MethodId)).ToListAsync(ct);
        var categories = await db.Set<ShippingMethodExcludedCategory>().AsNoTracking().Where(c => ids.Contains(c.MethodId)).ToListAsync(ct);

        var country = ctx.CountryCode.Trim().ToUpperInvariant();
        // Only looked up when some rule needs it.
        Guid? zone = zones.Count > 0 ? await ShippingZoneRules.ResolveAsync(db, country, ctx.PostalCode, ct) : null;
        var groups = methods.Any(m => m.CustomerGroupId != null) && ctx.CustomerId is { } customer
            ? (await db.Set<CustomerGroupMember>().AsNoTracking().Where(m => m.CustomerId == customer).Select(m => m.GroupId).ToListAsync(ct)).ToHashSet()
            : [];
        var inBasket = ctx.ProductIds.ToHashSet();
        var basketCategories = categories.Count > 0
            ? (await CategoryCoverage.ForProductsAsync(db, inBasket, ct)).Values.SelectMany(c => c).ToHashSet()
            : [];

        var allowed = new HashSet<Guid>();
        foreach (var m in methods)
        {
            var toCountries = countries.Where(c => c.MethodId == m.Id).Select(c => c.CountryCode).ToList();
            var toZones = zones.Where(z => z.MethodId == m.Id).Select(z => z.ZoneId).ToList();
            if ((toCountries.Count > 0 || toZones.Count > 0) && !toCountries.Contains(country) && !(zone is { } z && toZones.Contains(z))) continue;
            if (m.MinWeightGrams is { } minW && ctx.WeightGrams < minW) continue;
            if (m.MaxWeightGrams is { } maxW && ctx.WeightGrams > maxW) continue;
            if (ctx.GoodsValue is { } goods)
            {
                if (m.MinGoodsValue is { } minV && goods < minV) continue;
                if (m.MaxGoodsValue is { } maxV && goods > maxV) continue;
            }
            if (m.CustomerGroupId is { } group && !groups.Contains(group)) continue;
            if (products.Any(p => p.MethodId == m.Id && inBasket.Contains(p.ProductId))) continue;
            if (categories.Any(c => c.MethodId == m.Id && basketCategories.Contains(c.CategoryId))) continue;
            allowed.Add(m.Id);
        }
        return allowed;
    }

    public static async Task<bool> AllowsAsync(PiranhaCommerceDbContext db, ShippingMethod method, ShippingRuleContext ctx, CancellationToken ct)
        => (await AllowedAsync(db, [method], ctx, ct)).Contains(method.Id);

    /// <summary>
    /// Of methods that share an <see cref="ShippingMethod.OptionGroup"/>, only the cheapest is kept (the first in list order on a tie). Used for
    /// the shipping options only: a buyer who chooses a dearer method through the API simply pays for it.
    /// </summary>
    public static IReadOnlyList<(ShippingMethod Method, decimal Price)> CheapestOfEachGroup(IReadOnlyList<(ShippingMethod Method, decimal Price)> priced)
    {
        var keep = priced.Where(p => !string.IsNullOrWhiteSpace(p.Method.OptionGroup))
            .GroupBy(p => p.Method.OptionGroup!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderBy(p => p.Price).First().Method.Id).ToHashSet();
        return priced.Where(p => string.IsNullOrWhiteSpace(p.Method.OptionGroup) || keep.Contains(p.Method.Id)).ToList();
    }
}

/// <summary>Each product's categories with all their ancestors, so a rule naming a category covers its sub-categories.</summary>
internal static class CategoryCoverage
{
    public static async Task<Dictionary<Guid, HashSet<Guid>>> ForProductsAsync(PiranhaCommerceDbContext db, IReadOnlyCollection<Guid> productIds, CancellationToken ct)
    {
        var coverage = new Dictionary<Guid, HashSet<Guid>>();
        var ids = productIds.Distinct().ToList();
        var links = await db.Set<ProductCategory>().AsNoTracking().Where(pc => ids.Contains(pc.ProductId)).ToListAsync(ct);
        if (links.Count == 0) return coverage;
        var parents = await db.Set<Category>().AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.ParentId, ct);
        foreach (var byProduct in links.GroupBy(x => x.ProductId))
        {
            var all = new HashSet<Guid>();
            foreach (var link in byProduct)
            {
                Guid? c = link.CategoryId;
                while (c is { } id && all.Add(id)) c = parents.GetValueOrDefault(id);
            }
            coverage[byProduct.Key] = all;
        }
        return coverage;
    }
}

/// <summary>Counts shipping methods limited to each zone, for the zone pages.</summary>
internal sealed class ShippingMethodZoneUsage(PiranhaCommerceDbContext db) : IShippingZoneUsage
{
    public async Task<IReadOnlyDictionary<Guid, int>> CountAsync(IReadOnlyCollection<Guid> zoneIds, CancellationToken ct = default) =>
        await db.Set<ShippingMethodZone>().AsNoTracking().Where(z => zoneIds.Contains(z.ZoneId))
            .GroupBy(z => z.ZoneId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
}
