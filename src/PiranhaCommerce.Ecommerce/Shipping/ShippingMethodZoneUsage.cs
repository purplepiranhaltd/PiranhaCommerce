using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Counts shipping methods limited to each zone, for the zone pages.</summary>
internal sealed class ShippingMethodZoneUsage(PiranhaCommerceDbContext db) : IShippingZoneUsage
{
    public async Task<IReadOnlyDictionary<Guid, int>> CountAsync(IReadOnlyCollection<Guid> zoneIds, CancellationToken ct = default) =>
        await db.Set<ShippingMethodZone>().AsNoTracking().Where(z => zoneIds.Contains(z.ZoneId))
            .GroupBy(z => z.ZoneId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
}
