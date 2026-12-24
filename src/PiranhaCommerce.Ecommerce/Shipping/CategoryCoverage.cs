using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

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
