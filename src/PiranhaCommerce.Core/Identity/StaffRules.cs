using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Core.Identity;

/// <summary>
/// Who may see and change whom, for the person making the current call. Someone who manages staff for the whole business sees everyone;
/// someone who manages staff at a location sees only the people with a role there. Nobody gives, takes away or takes over (by changing an
/// account) a role holding permissions they do not have themselves. With no caller (start-up work) everything is allowed.
/// </summary>
public sealed class StaffRules(
    StaffCaller caller, StaffPermissionService permissions, UserManager<PiranhaCommerceUser> users,
    RoleManager<PiranhaCommerceRole> roles, IServiceProvider services)
{
    private IStaffLocationGrants? Locations => services.GetService<IStaffLocationGrants>();

    /// <summary>The caller's access, or null when no person is behind the work.</summary>
    public async Task<StaffAccess?> CallerAsync(CancellationToken ct = default) =>
        caller.UserId is not { } id ? null
        : caller.IsAdministrator ? new StaffAccess(true, new HashSet<string>())
        : await permissions.ForUserAsync(id, ct);

    public async Task<bool> ManagesEverywhereAsync(CancellationToken ct = default) =>
        await CallerAsync(ct) is not { } me || me.ManagesStaffEverywhere;

    /// <summary>A role's permissions with implied ones; null for Administrator, which only an administrator may give.</summary>
    public async Task<IReadOnlySet<string>?> PermissionsOfAsync(string role) =>
        role == PiranhaCommerceRoles.Administrator ? null
        : await roles.FindByNameAsync(role) is { } r
            ? permissions.Catalog.Expand((await roles.GetClaimsAsync(r)).Where(c => c.Type == StaffPermissionService.ClaimType).Select(c => c.Value))
            : new HashSet<string>();

    public async Task<bool> MayGiveEverywhereAsync(string role, CancellationToken ct = default) =>
        await CallerAsync(ct) is not { } me || me.IsAdministrator || (await PermissionsOfAsync(role) is { } keys && me.MayGiveEverywhere(keys));

    public async Task<bool> MayGiveAtAsync(string role, Guid locationId, bool andBelow, CancellationToken ct = default) =>
        await CallerAsync(ct) is not { } me || me.IsAdministrator || (await PermissionsOfAsync(role) is { } keys && me.MayGiveAt(keys, locationId, andBelow));

    public async Task EnsureMayGiveEverywhereAsync(IEnumerable<string> changed, CancellationToken ct = default)
    {
        foreach (var role in changed)
            if (!await MayGiveEverywhereAsync(role, ct))
                throw new PiranhaCommerceForbiddenException($"You cannot give or take away \"{role}\" for the whole business, because it allows things you may not do yourself.");
    }

    public async Task EnsureMayGiveAtAsync(string role, Guid locationId, bool andBelow, CancellationToken ct = default)
    {
        if (!await MayGiveAtAsync(role, locationId, andBelow, ct))
            throw new PiranhaCommerceForbiddenException($"You cannot give or take away \"{role}\" there, because it allows things you may not do yourself, or reaches further than you manage.");
    }

    public async Task<IReadOnlyList<StaffPlacement>> PlacementsAsync(Guid? userId, CancellationToken ct = default) =>
        Locations is { } source ? await source.ListPlacementsAsync(userId, ct) : [];

    /// <summary>Whether the caller sees this person at all: themselves, everyone for a whole-business manager, otherwise those in their area.</summary>
    public async Task<bool> SeesAsync(Guid userId, CancellationToken ct = default) =>
        await CallerAsync(ct) is not { } me || me.ManagesStaffEverywhere || userId == caller.UserId
        || (await PlacementsAsync(userId, ct)).Any(p => me.ManagesStaffAt(p.LocationId));

    /// <summary>Of everyone, those the caller sees. Null means all of them.</summary>
    public async Task<HashSet<Guid>?> VisibleAsync(CancellationToken ct = default)
    {
        if (await CallerAsync(ct) is not { } me || me.ManagesStaffEverywhere) return null;
        var visible = (await PlacementsAsync(null, ct)).Where(p => me.ManagesStaffAt(p.LocationId)).Select(p => p.UserId).ToHashSet();
        visible.Add(caller.UserId!.Value);
        return visible;
    }

    /// <summary>
    /// Whether the caller may change this person's account (email, name, password, two-factor, on or off). Whoever can do that can become
    /// them, so every role they hold must be one the caller could give; and for a location's manager, they may work nowhere else.
    /// </summary>
    public async Task<bool> MayChangeAccountAsync(PiranhaCommerceUser user, CancellationToken ct = default)
    {
        if (await CallerAsync(ct) is not { } me || me.IsAdministrator || user.Id == caller.UserId) return true;
        var business = await users.GetRolesAsync(user);
        if (business.Contains(PiranhaCommerceRoles.Administrator)) return false;
        var placements = await PlacementsAsync(user.Id, ct);
        if (!me.ManagesStaffEverywhere && (business.Count > 0 || placements.Count == 0)) return false;
        foreach (var role in business)
            if (!await MayGiveEverywhereAsync(role, ct)) return false;
        foreach (var p in placements)
            if (!await MayGiveAtAsync(p.Role, p.LocationId, p.PassDown, ct)) return false;
        return true;
    }

    public async Task EnsureMayChangeAccountAsync(PiranhaCommerceUser user, CancellationToken ct = default)
    {
        caller.EnsureMayManage(await users.IsInRoleAsync(user, PiranhaCommerceRoles.Administrator));
        if (!await MayChangeAccountAsync(user, ct))
            throw new PiranhaCommerceForbiddenException("You cannot change this person's account: they also work somewhere you do not manage, or hold a role you could not give.");
    }
}