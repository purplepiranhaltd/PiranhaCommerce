using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ShippingZoneService(PiranhaCommerceDbContext db, IEnumerable<IShippingZoneUsage> usage) : IShippingZoneService
{
    public async Task<IReadOnlyList<ShippingZoneDto>> ListAsync(CancellationToken ct = default)
    {
        var zones = await db.Set<ShippingZone>().AsNoTracking().OrderBy(z => z.Position).ThenBy(z => z.Name).ThenBy(z => z.Id).ToListAsync(ct);
        return await ToDtosAsync(zones, ct);
    }

    public async Task<ShippingZoneDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var zone = await db.Set<ShippingZone>().AsNoTracking().FirstOrDefaultAsync(z => z.Id == id, ct);
        return zone is null ? null : (await ToDtosAsync([zone], ct))[0];
    }

    public async Task<ShippingZoneDto> CreateAsync(ShippingZoneInput input, CancellationToken ct = default)
    {
        var rows = await CheckAsync(input, null, ct);
        var zone = new ShippingZone { Name = input.Name.Trim(), Position = input.Position };
        db.Add(zone);
        foreach (var r in rows) db.Add(new ShippingZoneRegion { ZoneId = zone.Id, CountryCode = r.Country, Prefix = r.Prefix });
        await SaveAsync(ct);
        return (await GetAsync(zone.Id, ct))!;
    }

    public async Task<ShippingZoneDto?> UpdateAsync(Guid id, ShippingZoneInput input, CancellationToken ct = default)
    {
        if (!await db.Set<ShippingZone>().AnyAsync(z => z.Id == id, ct)) return null;
        var rows = await CheckAsync(input, id, ct);
        var strategy = db.Database.CreateExecutionStrategy();
        var found = await strategy.ExecuteInTransactionAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                var zone = await db.Set<ShippingZone>().FirstOrDefaultAsync(z => z.Id == id, token);
                if (zone is null) return false;
                zone.Name = input.Name.Trim(); zone.Position = input.Position; zone.UpdatedUtc = DateTimeOffset.UtcNow;
                await db.Set<ShippingZoneRegion>().Where(r => r.ZoneId == id).ExecuteDeleteAsync(token);
                foreach (var r in rows) db.Add(new ShippingZoneRegion { ZoneId = id, CountryCode = r.Country, Prefix = r.Prefix });
                await SaveAsync(token);
                return true;
            },
            async token => await db.Set<ShippingZoneRegion>().AsNoTracking().CountAsync(r => r.ZoneId == id, token) == rows.Count,
            ct);
        return found ? await GetAsync(id, ct) : null;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        if (!await db.Set<ShippingZone>().AnyAsync(z => z.Id == id, ct)) return false;
        if ((await CountUsesAsync([id], ct)).GetValueOrDefault(id) > 0)
            throw new PiranhaCommerceConflictException("Shipping rates or shipping methods use this zone. Change those first.");
        try { return await db.DeleteTrackedAsync<ShippingZone>(z => z.Id == id, ct) > 0; }
        catch (DbUpdateException) { throw new PiranhaCommerceConflictException("Shipping rates or shipping methods use this zone. Change those first."); } // a rate was added just now
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceValidationException(nameof(ShippingZoneInput.Regions), "A country and postcode start can only be in one zone, and another zone already has one of these.");
        }
    }

    /// <summary>The rows the input stands for, or a validation error: a bad region, a repeat within the zone, or one that another zone holds.</summary>
    private async Task<List<(string Country, string Prefix)>> CheckAsync(ShippingZoneInput input, Guid? zoneId, CancellationToken ct)
    {
        ModelValidator.ValidateOrThrow(input);
        var rows = new List<(string Country, string Prefix)>();
        foreach (var region in input.Regions)
        {
            ModelValidator.ValidateOrThrow(region);
            var country = region.CountryCode.ToUpperInvariant();
            var prefixes = region.PostcodePrefixes.Select(ShippingZoneRules.NormalizePostcode).Where(p => p.Length > 0).Distinct().ToList();
            if (country == ShippingZoneRules.Everywhere && prefixes.Count > 0)
                throw new PiranhaCommerceValidationException(nameof(ShippingZoneInput.Regions), "Everywhere else cannot be limited to postcodes.");
            if (region.PostcodePrefixes.Count > 0 && prefixes.Count == 0)
                throw new PiranhaCommerceValidationException(nameof(ShippingZoneInput.Regions), "A postcode start needs letters or digits.");
            if (prefixes.Count == 0) rows.Add((country, ""));
            else rows.AddRange(prefixes.Select(p => (country, p)));
        }
        var repeat = rows.GroupBy(r => r).FirstOrDefault(g => g.Count() > 1);
        if (repeat is not null) throw new PiranhaCommerceValidationException(nameof(ShippingZoneInput.Regions), $"{Describe(repeat.Key)} is listed twice.");

        var countries = rows.Select(r => r.Country).Distinct().ToList();
        var taken = await db.Set<ShippingZoneRegion>().AsNoTracking().Where(r => countries.Contains(r.CountryCode) && r.ZoneId != zoneId)
            .Select(r => new { r.CountryCode, r.Prefix, r.ZoneId }).ToListAsync(ct);
        var clash = taken.FirstOrDefault(t => rows.Contains((t.CountryCode, t.Prefix)));
        if (clash is not null)
        {
            var other = await db.Set<ShippingZone>().AsNoTracking().Where(z => z.Id == clash.ZoneId).Select(z => z.Name).FirstAsync(ct);
            throw new PiranhaCommerceValidationException(nameof(ShippingZoneInput.Regions), $"{Describe((clash.CountryCode, clash.Prefix))} is already in the zone \"{other}\".");
        }
        return rows;
    }

    private async Task<Dictionary<Guid, int>> CountUsesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        var total = new Dictionary<Guid, int>();
        foreach (var u in usage)
            foreach (var (zone, n) in await u.CountAsync(ids, ct)) total[zone] = total.GetValueOrDefault(zone) + n;
        return total;
    }

    private static string Describe((string Country, string Prefix) r) =>
        r.Country == ShippingZoneRules.Everywhere ? "Everywhere else" : r.Prefix.Length == 0 ? r.Country : $"{r.Country} {r.Prefix}";

    private async Task<IReadOnlyList<ShippingZoneDto>> ToDtosAsync(IReadOnlyList<ShippingZone> zones, CancellationToken ct)
    {
        var ids = zones.Select(z => z.Id).ToList();
        var regions = await db.Set<ShippingZoneRegion>().AsNoTracking().Where(r => ids.Contains(r.ZoneId)).ToListAsync(ct);
        var counts = await CountUsesAsync(ids, ct);
        return zones.Select(z => new ShippingZoneDto(z.Id, z.Name, z.Position,
            regions.Where(r => r.ZoneId == z.Id).GroupBy(r => r.CountryCode).OrderBy(g => g.Key)
                .Select(g => new ShippingZoneRegionDto(g.Key, g.Where(r => r.Prefix.Length > 0).Select(r => r.Prefix).Order(StringComparer.Ordinal).ToList())).ToList(),
            counts.GetValueOrDefault(z.Id))).ToList();
    }
}
