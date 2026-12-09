using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Catalog;

/// <summary>A role a person holds at a location, and optionally at everything inside it.</summary>
public class StaffAssignment
{
    public Guid UserId { get; set; }
    public Guid LocationId { get; set; }
    public Guid RoleId { get; set; }
    public bool PassDown { get; set; }
}

/// <summary>Present when a person's whole-business roles do NOT give their stock and order permissions at every location.</summary>
public class StaffLocationLimit
{
    public Guid UserId { get; set; }
}

public sealed record StaffLocationsDto(Guid UserId, string Email, string? DisplayName, bool Active, IReadOnlyList<Guid> LocationIds);

/// <param name="LocationId">Where.</param>
/// <param name="Roles">Role names. Administrator cannot be one: it is for the whole business.</param>
/// <param name="PassDown">Also at every location inside this one.</param>
public sealed record StaffAssignmentDto(Guid LocationId, IReadOnlyList<string> Roles, bool PassDown);

/// <param name="BusinessRolesEverywhere">The stock and order permissions of the person's whole-business roles apply at every location.</param>
/// <param name="Assignments">Roles held at particular locations.</param>
public sealed record StaffAssignmentsDto(bool BusinessRolesEverywhere, IReadOnlyList<StaffAssignmentDto> Assignments);

public interface IStaffLocationService
{
    /// <summary>Every staff user with the locations they are limited to (an empty list means not limited).</summary>
    Task<IReadOnlyList<StaffLocationsDto>> ListAsync(CancellationToken ct = default);

    /// <summary>
    /// The older, simpler form: limits a user to these locations, where their whole-business roles then apply. An empty list removes the limit.
    /// Replaces anything set with <see cref="SetAssignmentsAsync"/>. Null when the user does not exist.
    /// </summary>
    [RequiresPermission(Permissions.StaffManage)]
    Task<StaffLocationsDto?> SetAsync(Guid userId, IReadOnlyList<Guid> locationIds, CancellationToken ct = default);

    /// <summary>Where a person's roles apply. Null when the user does not exist.</summary>
    Task<StaffAssignmentsDto?> GetAssignmentsAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Replaces where a person's roles apply. Null when the user does not exist.</summary>
    [RequiresPermission(Permissions.StaffManage)]
    Task<StaffAssignmentsDto?> SetAssignmentsAsync(Guid userId, StaffAssignmentsDto input, CancellationToken ct = default);

    /// <summary>True when the user holds the permission at the location. Also true when no user is behind the work.</summary>
    Task<bool> CanActAtAsync(Guid? userId, Guid locationId, string permission, CancellationToken ct = default);
}

internal sealed class StaffLocationService(
    PiranhaCommerceDbContext db, StaffCaller caller, UserManager<PiranhaCommerceUser> accounts, StaffPermissionService permissions,
    StaffRules rules, IStaffLocationGrants grants, IServiceProvider services) : IStaffLocationService
{
    public async Task<IReadOnlyList<StaffLocationsDto>> ListAsync(CancellationToken ct = default)
    {
        if (!await rules.ManagesEverywhereAsync(ct))
            throw new PiranhaCommerceForbiddenException("This list covers everyone, so it needs someone who manages staff for the whole business.");
        var users = await db.Set<PiranhaCommerceUser>().AsNoTracking().OrderBy(u => u.Email).Select(u => new { u.Id, u.Email, u.DisplayName, u.Active }).ToListAsync(ct);
        var rows = await db.Set<StaffLocation>().AsNoTracking().Select(r => new { r.UserId, r.LocationId }).ToListAsync(ct);
        var limited = (await db.Set<StaffLocationLimit>().AsNoTracking().Select(l => l.UserId).ToListAsync(ct)).ToHashSet();
        var assigned = await db.Set<StaffAssignment>().AsNoTracking().Select(a => new { a.UserId, a.LocationId }).ToListAsync(ct);
        rows.AddRange(assigned.Where(a => limited.Contains(a.UserId)));
        return users.Select(u => new StaffLocationsDto(u.Id, u.Email ?? "", u.DisplayName, u.Active,
            rows.Where(r => r.UserId == u.Id).Select(r => r.LocationId).Distinct().Order().ToList())).ToList();
    }

    public async Task<StaffLocationsDto?> SetAsync(Guid userId, IReadOnlyList<Guid> locationIds, CancellationToken ct = default)
    {
        if (await FindAsync(userId, ct) is not { } user) return null;
        if (!await rules.ManagesEverywhereAsync(ct)) throw new PiranhaCommerceForbiddenException("This needs someone who manages staff for the whole business.");
        EnsureNotSelf(userId);
        await rules.EnsureMayChangeAccountAsync(user, ct);
        await rules.EnsureMayGiveEverywhereAsync(await accounts.GetRolesAsync(user), ct);
        var wanted = locationIds.Distinct().ToList();
        if (wanted.Count > 0) await EnsureCanBeLimitedAsync(user);
        await EnsureLocationsExistAsync(wanted, "locationIds", ct);
        var before = await DescribeAsync(userId, ct);
        await ReplaceAsync(userId, () =>
        {
            foreach (var id in wanted) db.Add(new StaffLocation { UserId = userId, LocationId = id });
        }, ct);
        await RecordAsync(userId, before, ct);
        return new StaffLocationsDto(user.Id, user.Email ?? "", user.DisplayName, user.Active, wanted.Order().ToList());
    }

    public async Task<StaffAssignmentsDto?> GetAssignmentsAsync(Guid userId, CancellationToken ct = default)
    {
        if (await accounts.FindByIdAsync(userId.ToString()) is not { } user || !await rules.SeesAsync(userId, ct)) return null;
        var (everywhere, rows) = await ReadAsync(user, ct);
        // A location's manager is shown only what is in their area.
        if (await rules.CallerAsync(ct) is { ManagesStaffEverywhere: false } me) rows = rows.Where(r => me.ManagesStaffAt(r.LocationId)).ToList();
        return new(everywhere, rows.GroupBy(r => (r.LocationId, r.PassDown)).OrderBy(g => g.Key.LocationId).ThenBy(g => g.Key.PassDown)
            .Select(g => new StaffAssignmentDto(g.Key.LocationId, g.Select(x => x.Role).Order().ToList(), g.Key.PassDown)).ToList());
    }

    public async Task<StaffAssignmentsDto?> SetAssignmentsAsync(Guid userId, StaffAssignmentsDto input, CancellationToken ct = default)
    {
        if (await FindAsync(userId, ct) is not { } user) return null;
        EnsureNotSelf(userId);
        var asked = input.Assignments ?? [];
        if (!input.BusinessRolesEverywhere || asked.Count > 0) await EnsureCanBeLimitedAsync(user);
        await EnsureLocationsExistAsync(asked.Select(a => a.LocationId).Distinct().ToList(), "assignments", ct);

        var roleIds = new Dictionary<string, (Guid Id, string Name)>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in await db.Set<PiranhaCommerceRole>().AsNoTracking().ToListAsync(ct)) roleIds[r.Name!] = (r.Id, r.Name!);
        var wanted = new List<StaffPlacement>();
        foreach (var a in asked)
        {
            if (a.Roles is not { Count: > 0 }) throw new PiranhaCommerceValidationException("assignments", "Choose at least one role for each location.");
            if (a.Roles.Contains(PiranhaCommerceRoles.Administrator, StringComparer.OrdinalIgnoreCase))
                throw new PiranhaCommerceValidationException("assignments", "Administrator is for the whole business, so it cannot be given at a location.");
            if (a.Roles.FirstOrDefault(r => !roleIds.ContainsKey(r)) is { } unknown)
                throw new PiranhaCommerceValidationException("assignments", $"There is no role called \"{unknown}\".");
            wanted.AddRange(a.Roles.Select(r => new StaffPlacement(userId, a.LocationId, roleIds[r].Name, a.PassDown)));
        }
        wanted = wanted.Distinct().ToList();

        var (everywhereNow, current) = await ReadAsync(user, ct);
        var everywhere = input.BusinessRolesEverywhere;
        if (await rules.CallerAsync(ct) is { ManagesStaffEverywhere: false } me)
        {
            // They replace only what is in their area; the rest of the person's roles stay exactly as they are.
            everywhere = everywhereNow;
            if (wanted.Any(w => !me.ManagesStaffAt(w.LocationId)))
                throw new PiranhaCommerceForbiddenException("You can only give roles at locations you manage staff for.");
            wanted.AddRange(current.Where(c => !me.ManagesStaffAt(c.LocationId)));
        }
        if (wanted.Select(w => (w.LocationId, w.Role)).Distinct().Count() != wanted.Count)
            throw new PiranhaCommerceValidationException("assignments", "Give each role once at a location.");

        // Only what changes has to be within the caller's own powers.
        foreach (var changed in wanted.Except(current).Concat(current.Except(wanted)))
            await rules.EnsureMayGiveAtAsync(changed.Role, changed.LocationId, changed.PassDown, ct);
        if (everywhere != everywhereNow) await rules.EnsureMayGiveEverywhereAsync(await accounts.GetRolesAsync(user), ct);

        var before = await DescribeAsync(userId, ct);
        await ReplaceAsync(userId, () =>
        {
            if (!everywhere) db.Add(new StaffLocationLimit { UserId = userId });
            foreach (var w in wanted)
                db.Add(new StaffAssignment { UserId = userId, LocationId = w.LocationId, RoleId = roleIds[w.Role].Id, PassDown = w.PassDown });
        }, ct);
        await RecordAsync(userId, before, ct);
        return await GetAssignmentsAsync(userId, ct) ?? new StaffAssignmentsDto(everywhere, []); // they may have left the caller's area
    }

    // Both stored forms, as one list of roles at locations.
    private async Task<(bool BusinessRolesEverywhere, List<StaffPlacement> Rows)> ReadAsync(PiranhaCommerceUser user, CancellationToken ct)
    {
        var older = await db.Set<StaffLocation>().AsNoTracking().AnyAsync(r => r.UserId == user.Id, ct);
        var limited = older || await db.Set<StaffLocationLimit>().AsNoTracking().AnyAsync(l => l.UserId == user.Id, ct);
        return (!limited, (await grants.ListPlacementsAsync(user.Id, ct)).ToList());
    }

    private void EnsureNotSelf(Guid userId)
    {
        if (userId == caller.UserId) throw new PiranhaCommerceConflictException("You cannot change your own roles at a location. Ask another person who manages staff.");
    }
    public async Task<bool> CanActAtAsync(Guid? userId, Guid locationId, string permission, CancellationToken ct = default) =>
        userId is not { } id || (await permissions.ForUserAsync(id, ct)).HasAt(permission, locationId);

    // A person the caller cannot see is "not found". Only an administrator may change anything about an administrator.
    private async Task<PiranhaCommerceUser?> FindAsync(Guid userId, CancellationToken ct)
    {
        var user = await accounts.FindByIdAsync(userId.ToString());
        if (user is null || !await rules.SeesAsync(userId, ct)) return null;
        caller.EnsureMayManage(await accounts.IsInRoleAsync(user, PiranhaCommerceRoles.Administrator));
        return user;
    }

    private async Task EnsureCanBeLimitedAsync(PiranhaCommerceUser user)
    {
        if (await accounts.IsInRoleAsync(user, PiranhaCommerceRoles.Administrator))
            throw new PiranhaCommerceValidationException("userId", "An administrator can do everything everywhere, so cannot be limited to locations. Take the role away first.");
    }

    private async Task EnsureLocationsExistAsync(List<Guid> ids, string field, CancellationToken ct)
    {
        if (await db.Set<StockLocation>().AsNoTracking().CountAsync(l => ids.Contains(l.Id), ct) != ids.Count)
            throw new PiranhaCommerceValidationException(field, "One of those locations does not exist.");
    }

    // All three tables are cleared first, so a person is always described by one form or the other.
    private async Task ReplaceAsync(Guid userId, Action add, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await db.Set<StaffLocation>().Where(r => r.UserId == userId).ExecuteDeleteAsync(ct);
            await db.Set<StaffAssignment>().Where(r => r.UserId == userId).ExecuteDeleteAsync(ct);
            await db.Set<StaffLocationLimit>().Where(r => r.UserId == userId).ExecuteDeleteAsync(ct);
            add();
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        });
        permissions.Invalidate();
    }

    // For the audit log: everything the person has, whatever the caller can see of it.
    private async Task<string> DescribeAsync(Guid userId, CancellationToken ct)
    {
        var (everywhere, rows) = await ReadAsync((await accounts.FindByIdAsync(userId.ToString()))!, ct);
        var codes = await db.Set<StockLocation>().AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.Code, ct);
        var places = rows.GroupBy(r => (r.LocationId, r.PassDown))
            .Select(g => $"{codes[g.Key.LocationId]}{(g.Key.PassDown ? " and below" : "")}: {string.Join(", ", g.Select(r => r.Role).Order())}").Order();
        return string.Join("; ", places.Prepend(everywhere ? "stock and orders everywhere" : "stock and orders only where listed"));
    }

    private async Task RecordAsync(Guid userId, string before, CancellationToken ct)
    {
        var after = await DescribeAsync(userId, ct);
        if (before != after && services.GetService<IAuditTrail>() is { } trail)
            await trail.RecordUpdateAsync("StaffUser", userId.ToString(), $"StaffUser {userId} locations changed", [new AuditChange("Locations", before, after)], ct);
    }
}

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