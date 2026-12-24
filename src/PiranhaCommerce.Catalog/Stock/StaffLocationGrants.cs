using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Catalog;

/// <summary>Turns what is stored about locations into the roles that apply where.</summary>
internal sealed class StaffLocationGrants(PiranhaCommerceDbContext db) : IStaffLocationGrants
{
    public async Task<IReadOnlyList<StaffPlacement>> ListPlacementsAsync(Guid? userId, CancellationToken ct = default)
    {
        var assigned = await (from a in db.Set<StaffAssignment>().AsNoTracking()
                              join r in db.Set<PiranhaCommerceRole>().AsNoTracking() on a.RoleId equals r.Id
                              where userId == null || a.UserId == userId
                              select new { a.UserId, a.LocationId, a.PassDown, Role = r.Name! }).ToListAsync(ct);
        // The older form: a location means "my whole-business roles apply here".
        var older = await (from l in db.Set<StaffLocation>().AsNoTracking()
                           join ur in db.Set<IdentityUserRole<Guid>>().AsNoTracking() on l.UserId equals ur.UserId
                           join r in db.Set<PiranhaCommerceRole>().AsNoTracking() on ur.RoleId equals r.Id
                           where userId == null || l.UserId == userId
                           select new { l.UserId, l.LocationId, Role = r.Name! }).ToListAsync(ct);
        return assigned.Select(a => new StaffPlacement(a.UserId, a.LocationId, a.Role, a.PassDown))
            .Concat(older.Where(o => o.Role != PiranhaCommerceRoles.Administrator).Select(o => new StaffPlacement(o.UserId, o.LocationId, o.Role, false)))
            .ToList();
    }

    public async Task<IReadOnlyList<StaffPlace>> ListPlacesAsync(CancellationToken ct = default)
    {
        var all = (await db.Set<StockLocation>().AsNoTracking().OrderBy(l => l.Code).ToListAsync(ct))
            .Select(l => new StockLocationDto(l.Id, l.Code, l.Name, l.Active, l.Id == StockLocations.DefaultId, l.Id == StockLocations.DefaultId ? null : l.ParentId ?? StockLocations.DefaultId))
            .ToList();
        return StockLocationTree.Flatten(all).Select(x => new StaffPlace(x.Location.Id, x.Location.Code, x.Location.Name, x.Depth, x.Location.Active)).ToList();
    }

    public async Task<IReadOnlyList<string>> AddAsync(Guid userId, Guid locationId, IReadOnlyList<string> roles, bool passDown, CancellationToken ct = default)
    {
        // Someone limited in the older form is rewritten in the current one first, meaning exactly the same.
        var older = await db.Set<StaffLocation>().AsNoTracking().AnyAsync(l => l.UserId == userId, ct);
        var existing = older ? await ListPlacementsAsync(userId, ct) : [];
        var names = await db.Set<PiranhaCommerceRole>().AsNoTracking().ToListAsync(ct);
        Guid IdOf(string role) => names.First(r => string.Equals(r.Name, role, StringComparison.OrdinalIgnoreCase)).Id;

        var added = new List<string>();
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            added.Clear();
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            if (older)
            {
                await db.Set<StaffLocation>().Where(l => l.UserId == userId).ExecuteDeleteAsync(ct);
                if (!await db.Set<StaffLocationLimit>().AnyAsync(l => l.UserId == userId, ct)) db.Add(new StaffLocationLimit { UserId = userId });
                foreach (var p in existing) db.Add(new StaffAssignment { UserId = userId, LocationId = p.LocationId, RoleId = IdOf(p.Role) });
                await db.SaveChangesAsync(ct);
            }
            var there = await db.Set<StaffAssignment>().AsNoTracking().Where(a => a.UserId == userId && a.LocationId == locationId).Select(a => a.RoleId).ToListAsync(ct);
            foreach (var role in roles.Where(r => !there.Contains(IdOf(r))))
            {
                db.Add(new StaffAssignment { UserId = userId, LocationId = locationId, RoleId = IdOf(role), PassDown = passDown });
                added.Add(role);
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        });
        return added;
    }

    public async Task<StaffGrants> GetAsync(Guid userId, IReadOnlyList<string> businessRoles, CancellationToken ct = default)
    {
        // Limits set in the older form: the person's whole-business roles apply at those locations and nowhere else.
        var older = await db.Set<StaffLocation>().AsNoTracking().Where(r => r.UserId == userId).Select(r => r.LocationId).ToListAsync(ct);
        if (older.Count > 0) return new(false, [], older.ToDictionary(id => id, _ => businessRoles), new Dictionary<Guid, IReadOnlyList<string>>());

        var limited = await db.Set<StaffLocationLimit>().AsNoTracking().AnyAsync(l => l.UserId == userId, ct);
        var rows = await (from a in db.Set<StaffAssignment>().AsNoTracking()
                          join r in db.Set<PiranhaCommerceRole>().AsNoTracking() on a.RoleId equals r.Id
                          where a.UserId == userId
                          select new { a.LocationId, a.PassDown, Role = r.Name! }).ToListAsync(ct);
        if (rows.Count == 0) return limited ? StaffGrants.Unlimited with { BusinessRolesEverywhere = false } : StaffGrants.Unlimited;

        var tree = (await db.Set<StockLocation>().AsNoTracking().Select(l => new { l.Id, l.ParentId }).ToListAsync(ct))
            .Select(l => new StockLocationDto(l.Id, "", "", true, l.Id == StockLocations.DefaultId, l.Id == StockLocations.DefaultId ? null : l.ParentId ?? StockLocations.DefaultId))
            .ToList();
        var everywhere = new List<string>();
        var at = new Dictionary<Guid, HashSet<string>>();
        var below = new Dictionary<Guid, HashSet<string>>();
        static void Put(Dictionary<Guid, HashSet<string>> into, Guid location, string role)
        {
            if (!into.TryGetValue(location, out var roles)) into[location] = roles = new(StringComparer.OrdinalIgnoreCase);
            roles.Add(role);
        }
        foreach (var row in rows)
        {
            if (row.PassDown && row.LocationId == StockLocations.DefaultId) { everywhere.Add(row.Role); continue; }
            IEnumerable<Guid> covered = row.PassDown ? StockLocationTree.SelfAndBelow(tree, row.LocationId) : [row.LocationId];
            foreach (var id in covered)
            {
                Put(at, id, row.Role);
                if (row.PassDown) Put(below, id, row.Role);
            }
        }
        static Dictionary<Guid, IReadOnlyList<string>> Lists(Dictionary<Guid, HashSet<string>> from) => from.ToDictionary(x => x.Key, x => (IReadOnlyList<string>)x.Value.ToList());
        return new(!limited, everywhere, Lists(at), Lists(below));
    }

    public async Task<int> CountRoleHoldersAsync(Guid roleId, CancellationToken ct = default) =>
        await db.Set<StaffAssignment>().AsNoTracking().Where(a => a.RoleId == roleId).Select(a => a.UserId).Distinct().CountAsync(ct);
}
