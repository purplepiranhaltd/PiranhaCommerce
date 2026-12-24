using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Catalog;

public static class ProductVariants
{
    /// <summary>True when the product has options, so it is a parent that cannot be bought itself: a variant must be chosen.</summary>
    public static Task<bool> HasOptionsAsync(PiranhaCommerceDbContext db, Guid productId, CancellationToken ct = default) =>
        db.Set<ProductOption>().AnyAsync(o => o.ProductId == productId, ct);

    /// <summary>
    /// The categories each product counts as being in for pricing: its own, plus its parent's when it is a variant (variants are not put in
    /// categories themselves, so a category sale or group discount covers them through the parent).
    /// </summary>
    public static async Task<Dictionary<Guid, List<Guid>>> CategoriesAsync(PiranhaCommerceDbContext db, IReadOnlyCollection<Guid> productIds, CancellationToken ct = default)
    {
        var parentOf = await db.Set<ProductVariant>().AsNoTracking().Where(v => productIds.Contains(v.ProductId))
            .ToDictionaryAsync(v => v.ProductId, v => v.ParentProductId, ct);
        var all = productIds.Concat(parentOf.Values).Distinct().ToList();
        var direct = (await db.Set<ProductCategory>().AsNoTracking().Where(x => all.Contains(x.ProductId)).ToListAsync(ct))
            .GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => g.Select(x => x.CategoryId).ToList());
        var result = new Dictionary<Guid, List<Guid>>();
        foreach (var id in productIds)
        {
            var list = new List<Guid>(direct.GetValueOrDefault(id) ?? []);
            if (parentOf.TryGetValue(id, out var parent)) list.AddRange(direct.GetValueOrDefault(parent) ?? []);
            if (list.Count > 0) result[id] = list.Distinct().ToList();
        }
        return result;
    }
}
