using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Shipping.Manual;

/// <summary>Lets the zone pages count, and protect, the zones these rates use.</summary>
internal sealed class ManualShippingZoneUsage(PiranhaCommerceDbContext db) : IShippingZoneUsage
{
    public async Task<IReadOnlyDictionary<Guid, int>> CountAsync(IReadOnlyCollection<Guid> zoneIds, CancellationToken ct = default) =>
        (await db.Set<ManualShippingRate>().AsNoTracking().Where(r => r.ZoneId != null && zoneIds.Contains(r.ZoneId.Value)).GroupBy(r => r.ZoneId!.Value)
            .Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct)).ToDictionary(x => x.Key, x => x.N);
}
