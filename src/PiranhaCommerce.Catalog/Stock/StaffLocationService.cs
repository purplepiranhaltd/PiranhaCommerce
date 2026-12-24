using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Catalog;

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
