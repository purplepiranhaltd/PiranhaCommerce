using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal static class ShipmentQueries
{
    public static async Task<List<ShipmentDto>> ForOrderAsync(PiranhaCommerceDbContext db, Guid orderId, CancellationToken ct)
    {
        var shipments = await db.Set<Shipment>().AsNoTracking().Where(s => s.OrderId == orderId).OrderBy(s => s.ShippedUtc).ThenBy(s => s.Id).ToListAsync(ct);
        if (shipments.Count == 0) return [];
        var ids = shipments.Select(s => s.Id).ToList();
        var lines = await db.Set<ShipmentLine>().AsNoTracking().Where(l => ids.Contains(l.ShipmentId))
            .Join(db.Set<OrderLine>(), sl => sl.OrderLineId, ol => ol.Id, (sl, ol) => new { sl.ShipmentId, sl.OrderLineId, ol.Name, ol.Sku, sl.Quantity, ol.Position })
            .OrderBy(x => x.Position).ToListAsync(ct);
        return shipments.Select(s => new ShipmentDto(s.Id, s.OrderId, s.ShippedUtc, s.Carrier, s.TrackingNumber, s.TrackingUrl, s.Actor,
            lines.Where(l => l.ShipmentId == s.Id).Select(l => new ShipmentLineDto(l.OrderLineId, l.Name, l.Sku, l.Quantity)).ToList(), s.LocationId)).ToList();
    }

    public static ShipmentSummaryDto Summary(this ShipmentDto s) => new(s.Id, s.ShippedUtc, s.Carrier, s.TrackingNumber, s.TrackingUrl, s.Lines);
}
