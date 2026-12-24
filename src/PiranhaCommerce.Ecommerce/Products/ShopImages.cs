using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal static class ShopImages
{
    /// <summary>Each product's main picture, in one query.</summary>
    public static async Task<Dictionary<Guid, ShopImageDto>> FirstAsync(PiranhaCommerceDbContext db, IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        var rows = await db.Set<ProductImage>().AsNoTracking().Where(i => ids.Contains(i.ProductId)).OrderBy(i => i.Position).ThenBy(i => i.Id).ToListAsync(ct);
        return rows.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => { var i = g.First(); return new ShopImageDto(i.Id, ProductImageUrls.Prefix + i.Id, i.AltText, i.Width, i.Height); });
    }
}
