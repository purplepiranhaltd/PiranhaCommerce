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

/// <summary>Present when a person's whole-business roles do NOT give their stock permissions at every location.</summary>
public class StaffLocationLimit
{
    public Guid UserId { get; set; }
}

public sealed record StaffLocationsDto(Guid UserId, string Email, string? DisplayName, bool Active, IReadOnlyList<Guid> LocationIds);

/// <param name="LocationId">Where.</param>
/// <param name="Roles">Role names. Administrator cannot be one: it is for the whole business.</param>
/// <param name="PassDown">Also at every location inside this one.</param>
public sealed record StaffAssignmentDto(Guid LocationId, IReadOnlyList<string> Roles, bool PassDown);

/// <param name="BusinessRolesEverywhere">The stock permissions of the person's whole-business roles apply at every location.</param>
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
    IServiceProvider services) : IStaffLocationService
{
    public async Task<IReadOnlyList<StaffLocationsDto>> ListAsync(CancellationToken ct = default)
    {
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
        if (await FindAsync(userId) is not { } user) return null;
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
        var user = await accounts.FindByIdAsync(userId.ToString());
        if (user is null) return null;

        var older = await db.Set<StaffLocation>().AsNoTracking().Where(r => r.UserId == userId).Select(r => r.LocationId).ToListAsync(ct);
        if (older.Count > 0)
        {
            var business = (await accounts.GetRolesAsync(user)).Order().ToList();
            return new(false, older.Order().Select(id => new StaffAssignmentDto(id, business, false)).ToList());
        }

        var rows = await (from a in db.Set<StaffAssignment>().AsNoTracking()
                          join r in db.Set<PiranhaCommerceRole>().AsNoTracking() on a.RoleId equals r.Id
                          where a.UserId == userId
                          select new { a.LocationId, a.PassDown, Role = r.Name! }).ToListAsync(ct);
        var limited = await db.Set<StaffLocationLimit>().AsNoTracking().AnyAsync(l => l.UserId == userId, ct);
        return new(!limited, rows.GroupBy(r => r.LocationId).OrderBy(g => g.Key)
            .Select(g => new StaffAssignmentDto(g.Key, g.Select(x => x.Role).Order().ToList(), g.Any(x => x.PassDown))).ToList());
    }

    public async Task<StaffAssignmentsDto?> SetAssignmentsAsync(Guid userId, StaffAssignmentsDto input, CancellationToken ct = default)
    {
        if (await FindAsync(userId) is not { } user) return null;
        var wanted = input.Assignments ?? [];
        if (!input.BusinessRolesEverywhere || wanted.Count > 0) await EnsureCanBeLimitedAsync(user);
        if (wanted.Select(a => a.LocationId).Distinct().Count() != wanted.Count)
            throw new PiranhaCommerceValidationException("assignments", "Give each location once, with all its roles together.");
        await EnsureLocationsExistAsync(wanted.Select(a => a.LocationId).ToList(), "assignments", ct);

        var roleIds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in await db.Set<PiranhaCommerceRole>().AsNoTracking().ToListAsync(ct)) roleIds[r.Name!] = r.Id;
        foreach (var a in wanted)
        {
            if (a.Roles is not { Count: > 0 }) throw new PiranhaCommerceValidationException("assignments", "Choose at least one role for each location.");
            if (a.Roles.Contains(PiranhaCommerceRoles.Administrator, StringComparer.OrdinalIgnoreCase))
                throw new PiranhaCommerceValidationException("assignments", "Administrator is for the whole business, so it cannot be given at a location.");
            if (a.Roles.FirstOrDefault(r => !roleIds.ContainsKey(r)) is { } unknown)
                throw new PiranhaCommerceValidationException("assignments", $"There is no role called \"{unknown}\".");
        }

        var before = await DescribeAsync(userId, ct);
        await ReplaceAsync(userId, () =>
        {
            if (!input.BusinessRolesEverywhere) db.Add(new StaffLocationLimit { UserId = userId });
            foreach (var a in wanted)
                foreach (var role in a.Roles.Select(r => roleIds[r]).Distinct())
                    db.Add(new StaffAssignment { UserId = userId, LocationId = a.LocationId, RoleId = role, PassDown = a.PassDown });
        }, ct);
        await RecordAsync(userId, before, ct);
        return await GetAssignmentsAsync(userId, ct);
    }

    public async Task<bool> CanActAtAsync(Guid? userId, Guid locationId, string permission, CancellationToken ct = default) =>
        userId is not { } id || (await permissions.ForUserAsync(id, ct)).HasAt(permission, locationId);

    // Only an administrator may change anything about an administrator.
    private async Task<PiranhaCommerceUser?> FindAsync(Guid userId)
    {
        var user = await accounts.FindByIdAsync(userId.ToString());
        if (user is not null) caller.EnsureMayManage(await accounts.IsInRoleAsync(user, PiranhaCommerceRoles.Administrator));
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

    private async Task<string> DescribeAsync(Guid userId, CancellationToken ct)
    {
        var current = await GetAssignmentsAsync(userId, ct);
        var codes = await db.Set<StockLocation>().AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.Code, ct);
        var places = current!.Assignments.Select(a => $"{codes[a.LocationId]}{(a.PassDown ? " and below" : "")}: {string.Join(", ", a.Roles)}");
        return string.Join("; ", places.Prepend(current.BusinessRolesEverywhere ? "stock everywhere" : "stock only where listed"));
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
    public async Task<StaffGrants> GetAsync(Guid userId, IReadOnlyList<string> businessRoles, CancellationToken ct = default)
    {
        // Limits set in the older form: the person's whole-business roles apply at those locations and nowhere else.
        var older = await db.Set<StaffLocation>().AsNoTracking().Where(r => r.UserId == userId).Select(r => r.LocationId).ToListAsync(ct);
        if (older.Count > 0) return new(false, [], older.ToDictionary(id => id, _ => businessRoles));

        var limited = await db.Set<StaffLocationLimit>().AsNoTracking().AnyAsync(l => l.UserId == userId, ct);
        var rows = await (from a in db.Set<StaffAssignment>().AsNoTracking()
                          join r in db.Set<PiranhaCommerceRole>().AsNoTracking() on a.RoleId equals r.Id
                          where a.UserId == userId
                          select new { a.LocationId, a.PassDown, Role = r.Name! }).ToListAsync(ct);
        if (rows.Count == 0) return limited ? new(false, [], new Dictionary<Guid, IReadOnlyList<string>>()) : StaffGrants.Unlimited;

        var tree = (await db.Set<StockLocation>().AsNoTracking().Select(l => new { l.Id, l.ParentId }).ToListAsync(ct))
            .Select(l => new StockLocationDto(l.Id, "", "", true, l.Id == StockLocations.DefaultId, l.Id == StockLocations.DefaultId ? null : l.ParentId ?? StockLocations.DefaultId))
            .ToList();
        var everywhere = new List<string>();
        var at = new Dictionary<Guid, HashSet<string>>();
        foreach (var row in rows)
        {
            if (row.PassDown && row.LocationId == StockLocations.DefaultId) { everywhere.Add(row.Role); continue; }
            IEnumerable<Guid> covered = row.PassDown ? StockLocationTree.SelfAndBelow(tree, row.LocationId) : [row.LocationId];
            foreach (var id in covered)
            {
                if (!at.TryGetValue(id, out var roles)) at[id] = roles = new(StringComparer.OrdinalIgnoreCase);
                roles.Add(row.Role);
            }
        }
        return new(!limited, everywhere, at.ToDictionary(x => x.Key, x => (IReadOnlyList<string>)x.Value.ToList()));
    }

    public async Task<int> CountRoleHoldersAsync(Guid roleId, CancellationToken ct = default) =>
        await db.Set<StaffAssignment>().AsNoTracking().Where(a => a.RoleId == roleId).Select(a => a.UserId).Distinct().CountAsync(ct);
}