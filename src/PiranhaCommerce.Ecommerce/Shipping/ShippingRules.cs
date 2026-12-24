using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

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
