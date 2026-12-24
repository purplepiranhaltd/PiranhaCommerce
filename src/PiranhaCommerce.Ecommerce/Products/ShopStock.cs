using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal static class ShopStock
{
    /// <summary>
    /// Which of these products can be bought now: they have stock where online orders take it from, or (for a product that comes in options,
    /// which holds no stock itself) any of their variants does.
    /// </summary>
    public static async Task<HashSet<Guid>> InStockAsync(PiranhaCommerceDbContext db, IReadOnlyCollection<Guid> ids, IReadOnlyCollection<Guid> suppliers, CancellationToken ct)
    {
        var own = await db.Set<StockLevel>().AsNoTracking().Where(l => ids.Contains(l.ProductId) && suppliers.Contains(l.LocationId) && l.Quantity > 0).Select(l => l.ProductId).ToListAsync(ct);
        var viaVariants = await db.Set<ProductVariant>().AsNoTracking().Where(v => ids.Contains(v.ParentProductId)
                && db.Set<StockLevel>().Any(l => l.ProductId == v.ProductId && suppliers.Contains(l.LocationId) && l.Quantity > 0))
            .Select(v => v.ParentProductId).ToListAsync(ct);
        return [.. own, .. viaVariants];
    }
}
