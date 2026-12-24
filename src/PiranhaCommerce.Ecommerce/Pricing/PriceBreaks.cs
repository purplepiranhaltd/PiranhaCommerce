using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal static class PriceBreaks
{
    public static decimal UnitPrice(ProductPriceBreak b, decimal regular) => b.Price ?? GroupPricing.Percentage(regular, b.Percent ?? 0m);

    /// <summary>
    /// Lowers each product's price in <paramref name="prices"/> to a quantity break it has earned, if that is cheaper. <paramref name="regular"/> is the regular
    /// price (percentages come off it). Products not in <paramref name="quantities"/> count as one, which no break covers.
    /// </summary>
    public static async Task ApplyAsync(PiranhaCommerceDbContext db, Guid? customerId, IReadOnlyDictionary<Guid, decimal> regular, IReadOnlyDictionary<Guid, int> quantities, Dictionary<Guid, decimal> prices, CancellationToken ct)
    {
        var ids = quantities.Where(q => q.Value >= 2 && prices.ContainsKey(q.Key)).Select(q => q.Key).ToList();
        if (ids.Count == 0) return;
        var breaks = await db.Set<ProductPriceBreak>().AsNoTracking().Where(b => ids.Contains(b.ProductId)).ToListAsync(ct);
        if (breaks.Count == 0) return;
        var groups = await GroupsOfAsync(db, customerId, ct);
        foreach (var b in breaks)
        {
            if (b.MinQuantity > quantities[b.ProductId] || (b.GroupId is { } g && !groups.Contains(g))) continue;
            var unit = UnitPrice(b, regular[b.ProductId]);
            if (unit < prices[b.ProductId]) prices[b.ProductId] = unit;
        }
    }

    /// <summary>The breaks this shopper can use on each product that would be cheaper than <paramref name="single"/>, the price for one. Lowest quantity first, one per quantity.</summary>
    public static async Task<Dictionary<Guid, List<(int MinQuantity, decimal UnitPrice)>>> ForShopperAsync(PiranhaCommerceDbContext db, Guid? customerId, IReadOnlyDictionary<Guid, decimal> regular, IReadOnlyDictionary<Guid, decimal> single, CancellationToken ct)
    {
        var ids = regular.Keys.ToList();
        var breaks = await db.Set<ProductPriceBreak>().AsNoTracking().Where(b => ids.Contains(b.ProductId)).ToListAsync(ct);
        var result = new Dictionary<Guid, List<(int, decimal)>>();
        if (breaks.Count == 0) return result;
        var groups = await GroupsOfAsync(db, customerId, ct);
        foreach (var product in breaks.GroupBy(b => b.ProductId))
        {
            var list = new List<(int MinQuantity, decimal UnitPrice)>();
            var best = single[product.Key];
            foreach (var quantity in product.Where(b => b.GroupId is null || groups.Contains(b.GroupId.Value)).GroupBy(b => b.MinQuantity).OrderBy(g => g.Key))
            {
                var unit = quantity.Min(b => UnitPrice(b, regular[product.Key]));
                if (unit < best) { best = unit; list.Add((quantity.Key, unit)); } // only a real improvement on a smaller quantity is worth showing
            }
            if (list.Count > 0) result[product.Key] = list;
        }
        return result;
    }

    private static async Task<HashSet<Guid>> GroupsOfAsync(PiranhaCommerceDbContext db, Guid? customerId, CancellationToken ct) =>
        customerId is { } c ? (await db.Set<CustomerGroupMember>().AsNoTracking().Where(m => m.CustomerId == c).Select(m => m.GroupId).ToListAsync(ct)).ToHashSet() : [];
}
