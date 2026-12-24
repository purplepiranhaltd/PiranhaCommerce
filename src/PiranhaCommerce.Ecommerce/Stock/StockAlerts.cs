using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal static class StockAlerts
{
    /// <summary>Whether online orders can take this product now: stock at a location that supplies them.</summary>
    public static async Task<bool> IsAvailableAsync(PiranhaCommerceDbContext db, EcommerceOptions options, Guid productId, CancellationToken ct)
    {
        var suppliers = await OnlineSupply.LocationsAsync(db, options, ct);
        return await db.Set<StockLevel>().AsNoTracking().AnyAsync(l => l.ProductId == productId && suppliers.Contains(l.LocationId) && l.Quantity > 0, ct);
    }
}
