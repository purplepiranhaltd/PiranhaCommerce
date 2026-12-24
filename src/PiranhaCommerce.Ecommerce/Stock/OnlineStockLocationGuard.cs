using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Keeps a location in use while it supplies online orders, or holds stock taken for orders not yet sent.</summary>
internal sealed class OnlineStockLocationGuard(PiranhaCommerceDbContext db, IOptions<EcommerceOptions> options) : IStockLocationGuard
{
    public async Task<string?> WhyNeededAsync(Guid locationId, CancellationToken ct = default)
    {
        if ((await OnlineSupply.LocationsAsync(db, options.Value, ct)).Contains(locationId))
            return "Online orders take their stock from here. Choose other locations under Orders, then Online supply, first.";
        var waiting = await (from a in db.Set<OrderAllocation>().AsNoTracking()
                             join o in db.Set<Order>().AsNoTracking() on a.OrderId equals o.Id
                             where a.LocationId == locationId && a.QuantityShipped < a.Quantity && (o.Stage == OrderStage.Placed || o.Stage == OrderStage.Processing)
                             select a.Id).AnyAsync(ct);
        return waiting ? "Orders waiting to be sent take their stock from here. Send or cancel them first." : null;
    }
}