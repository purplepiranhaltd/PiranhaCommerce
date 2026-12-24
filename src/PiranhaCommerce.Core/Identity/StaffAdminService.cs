using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Core.Identity;

internal sealed class StaffAdminService(
    UserManager<PiranhaCommerceUser> users,
    RoleManager<PiranhaCommerceRole> roles,
    PermissionCatalog catalog,
    StaffPermissionService permissions,
    StaffCaller caller,
    StaffRules rules,
    IServiceProvider services) : IStaffAdminService
{
    private const string Administrator = PiranhaCommerceRoles.Administrator;

    private IAuditTrail? Trail => services.GetService<IAuditTrail>();

    public async Task<IReadOnlyList<StaffRoleDto>> ListRolesAsync(CancellationToken ct = default)
    {
        var result = new List<StaffRoleDto>();
        foreach (var role in roles.Roles.OrderBy(r => r.Name).ToList())
            result.Add(await ToDtoAsync(role) with { CanGive = await rules.MayGiveEverywhereAsync(role.Name!, ct) });
        // Administrator first, then by name (sorted here: databases differ on how text sorts).
        return result.OrderByDescending(r => r.IsAdministrator).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<StaffRoleDto?> GetRoleAsync(string name, CancellationToken ct = default) =>
        await roles.FindByNameAsync(name) is { } role ? await ToDtoAsync(role) : null;

    public async Task<StaffRoleDto> SaveRoleAsync(StaffRoleInput input, string? existingName = null, CancellationToken ct = default)
    {
        var name = (input.Name ?? "").Trim();
        if (name.Length == 0) throw new PiranhaCommerceValidationException(nameof(input.Name), "A role needs a name.");
        if (name.Length > 60) throw new PiranhaCommerceValidationException(nameof(input.Name), "A role's name can be at most 60 characters.");
        if (string.Equals(name, Administrator, StringComparison.OrdinalIgnoreCase) && !string.Equals(existingName, Administrator, StringComparison.Ordinal))
            throw new PiranhaCommerceValidationException(nameof(input.Name), "Administrator is the built-in role that can do everything. Choose another name.");

        var keys = (input.Permissions ?? []).Distinct(StringComparer.Ordinal).ToList();
        var unknown = keys.Where(k => !catalog.Exists(k)).ToList();
        if (unknown.Count > 0) throw new PiranhaCommerceValidationException(nameof(input.Permissions), "Unknown permission: " + string.Join(", ", unknown) + ".");

        if (await rules.CallerAsync(ct) is { IsAdministrator: false } me)
        {
            var had = existingName is not null && await rules.PermissionsOfAsync(existingName) is { } old ? old : new HashSet<string>();
            if (!me.ManagesStaffEverywhere || catalog.Expand(keys).Any(k => !had.Contains(k) && !me.Whole.Contains(k)))
                throw new PiranhaCommerceForbiddenException("You cannot add a permission to a role that you do not have yourself.");
        }

        PiranhaCommerceRole role;
        List<string> before;
        if (existingName is null)
        {
            if (await roles.FindByNameAsync(name) is not null)
                throw new PiranhaCommerceValidationException(nameof(input.Name), $"There is already a role called \"{name}\".");
            role = new PiranhaCommerceRole(name);
            Check(await roles.CreateAsync(role));
            before = [];
        }
        else
        {
            role = await roles.FindByNameAsync(existingName) ?? throw new PiranhaCommerceConflictException("That role no longer exists.");
            if (existingName == Administrator) throw new PiranhaCommerceValidationException(nameof(input.Name), "Administrator holds every permission and cannot be edited.");
            if (!keys.Contains(Permissions.StaffManage)) await EnsureCallerKeepsStaffAsync(role.Name!);
            if (!string.Equals(existingName, name, StringComparison.Ordinal))
            {
                if (await roles.FindByNameAsync(name) is { } other && other.Id != role.Id)
                    throw new PiranhaCommerceValidationException(nameof(input.Name), $"There is already a role called \"{name}\".");
                Check(await roles.SetRoleNameAsync(role, name));
                Check(await roles.UpdateAsync(role));
            }
            before = (await roles.GetClaimsAsync(role)).Where(c => c.Type == StaffPermissionService.ClaimType).Select(c => c.Value).ToList();
        }

        // Replace the set: remove what is no longer ticked, add what is new.
        foreach (var gone in before.Except(keys))
            Check(await roles.RemoveClaimAsync(role, new Claim(StaffPermissionService.ClaimType, gone)));
        foreach (var added in keys.Except(before))
            Check(await roles.AddClaimAsync(role, new Claim(StaffPermissionService.ClaimType, added)));

        permissions.Invalidate();
        await RecordAsync("StaffRole", name, existingName is null ? "created" : "changed",
            [new AuditChange("Permissions", Join(before), Join(keys)), .. existingName is not null && existingName != name ? [new AuditChange("Name", existingName, name)] : Array.Empty<AuditChange>()], ct);
        return await ToDtoAsync(role);
    }

    public async Task<bool> DeleteRoleAsync(string name, CancellationToken ct = default)
    {
        if (name == Administrator) throw new PiranhaCommerceConflictException("Administrator is built in and cannot be deleted.");
        if (await roles.FindByNameAsync(name) is not { } role) return false;
        var members = await users.GetUsersInRoleAsync(name);
        if (members.Count > 0)
            throw new PiranhaCommerceConflictException($"{members.Count} {(members.Count == 1 ? "person is" : "people are")} in \"{name}\". Move them to another role first.");
        if (services.GetService<IStaffLocationGrants>() is { } locations && await locations.CountRoleHoldersAsync(role.Id, ct) is var placed and > 0)
            throw new PiranhaCommerceConflictException($"{placed} {(placed == 1 ? "person has" : "people have")} \"{name}\" at a location. Remove it there first.");
        var held = (await roles.GetClaimsAsync(role)).Where(c => c.Type == StaffPermissionService.ClaimType).Select(c => c.Value).ToList();
        Check(await roles.DeleteAsync(role));
        permissions.Invalidate();
        await RecordAsync("StaffRole", name, "deleted", [new AuditChange("Permissions", Join(held), null)], ct);
        return true;
    }

    public async Task<IReadOnlyList<StaffUserDto>> ListStaffAsync(CancellationToken ct = default)
    {
        var visible = await rules.VisibleAsync(ct);
        var result = new List<StaffUserDto>();
        foreach (var user in users.Users.ToList().Where(u => !IsServiceAccount(u) && visible?.Contains(u.Id) != false)) // API keys have their own page
            result.Add(await ToDtoAsync(user));

        if (services.GetService<IStaffLocationGrants>() is { } locations)
        {
            var me = await rules.CallerAsync(ct);
            var order = (await locations.ListPlacesAsync(ct)).Select((p, i) => (p.Id, p.Name, Index: i)).ToDictionary(x => x.Id);
            var placed = (await locations.ListPlacementsAsync(null, ct))
                .Where(p => me is null || me.ManagesStaffEverywhere || me.ManagesStaffAt(p.LocationId)).ToLookup(p => p.UserId);
            result = result.Select(u => u with
            {
                AtLocations = placed[u.Id].GroupBy(p => (p.LocationId, p.PassDown)).OrderBy(g => order[g.Key.LocationId].Index)
                    .Select(g => $"{order[g.Key.LocationId].Name}{(g.Key.PassDown ? " and inside it" : "")}: {string.Join(", ", g.Select(p => p.Role).Order(StringComparer.OrdinalIgnoreCase))}")
                    .ToList(),
            }).ToList();
        }
        return result.OrderBy(u => u.Email, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IReadOnlyList<StaffPlaceChoice>> ListPlaceChoicesAsync(CancellationToken ct = default)
    {
        if (services.GetService<IStaffLocationGrants>() is not { } locations) return [];
        var me = await rules.CallerAsync(ct);
        var perLocation = new List<(string Name, IReadOnlySet<string> Keys)>();
        foreach (var name in roles.Roles.Select(r => r.Name!).ToList().Order(StringComparer.OrdinalIgnoreCase))
            if (await rules.PermissionsOfAsync(name) is { } keys && keys.Any(k => catalog.Find(k)?.PerLocation == true))
                perLocation.Add((name, keys)); // a role with nothing that applies at a location would do nothing there
        return (await locations.ListPlacesAsync(ct))
            .Where(p => p.Active && (me is null || me.ManagesStaffAt(p.Id)))
            .Select(p => new StaffPlaceChoice(p.Id, p.Code, p.Name, p.Depth,
                perLocation.Where(r => me is null || me.MayGiveAt(r.Keys, p.Id, false)).Select(r => r.Name).ToList(),
                me is null || me.ManagesStaffAt(p.Id, andBelow: true)))
            .ToList();
    }

    public async Task<Guid> AddToLocationAsync(string email, StaffPlacementInput at, CancellationToken ct = default)
    {
        var (locations, chosen) = await ValidPlacementAsync(at, ct);
        var user = await users.FindByEmailAsync((email ?? "").Trim());
        var business = user is null ? [] : await users.GetRolesAsync(user);
        // One answer for every "no", so this cannot be used to find out much about accounts the caller does not manage. Someone with no role
        // at all, or switched off, is refused: once at the caller's location they would count as wholly theirs, and could be taken over.
        // An administrator gets the same answer (they can already do everything), so that typing addresses does not find them.
        if (user is null || IsServiceAccount(user) || !user.Active || business.Contains(Administrator)
            || (business.Count == 0 && (await rules.PlacementsAsync(user.Id, ct)).Count == 0))
            throw new PiranhaCommerceValidationException("email", "No working member of staff uses that address. Ask someone who manages staff for the whole business.");
        if (user.Id == caller.UserId) throw new PiranhaCommerceConflictException("You cannot change your own roles at a location.");
        var added = await locations.AddAsync(user.Id, at.LocationId, chosen, at.PassDown, ct);
        if (added.Count == 0) throw new PiranhaCommerceValidationException("email", "They already have that role there.");
        permissions.Invalidate();
        await RecordAsync("StaffUser", user.Email!, "added to a location", [new AuditChange("Locations", null, await DescribeAsync(locations, at, added, ct))], ct);
        return user.Id;
    }

    // Checked before anything is saved: the location exists, the roles exist, and the caller may give them there.
    private async Task<(IStaffLocationGrants Locations, List<string> Roles)> ValidPlacementAsync(StaffPlacementInput at, CancellationToken ct)
    {
        var locations = services.GetService<IStaffLocationGrants>() ?? throw new PiranhaCommerceValidationException("at", "This shop has no locations.");
        var chosen = await ValidRolesAsync(at.Roles ?? [], "at");
        if (chosen.Count == 0) throw new PiranhaCommerceValidationException("at", "Choose at least one role for the location.");
        if (chosen.Contains(Administrator)) throw new PiranhaCommerceValidationException("at", "Administrator is for the whole business, so it cannot be given at a location.");
        if ((await locations.ListPlacesAsync(ct)).All(p => p.Id != at.LocationId))
            throw new PiranhaCommerceValidationException("at", "That location does not exist.");
        foreach (var role in chosen) await rules.EnsureMayGiveAtAsync(role, at.LocationId, at.PassDown, ct);
        return (locations, chosen);
    }

    private static async Task<string> DescribeAsync(IStaffLocationGrants locations, StaffPlacementInput at, IReadOnlyList<string> added, CancellationToken ct) =>
        $"{(await locations.ListPlacesAsync(ct)).First(p => p.Id == at.LocationId).Code}{(at.PassDown ? " and below" : "")}: {Join(added)}";

    public async Task<StaffUserDto> CreateStaffAsync(StaffUserInput input, CancellationToken ct = default)
    {
        var email = await ValidEmailAsync(input.Email, null);
        var name = ValidName(input.DisplayName);
        var chosen = await ValidRolesAsync(input.Roles ?? [], nameof(input.Roles));
        caller.EnsureMayManage(chosen.Contains(Administrator));
        if (!await rules.ManagesEverywhereAsync(ct) && (chosen.Count > 0 || input.At is null))
            throw new PiranhaCommerceForbiddenException("You manage staff at a location, so give the new person a role there and none for the whole business.");
        await rules.EnsureMayGiveEverywhereAsync(chosen, ct);
        var placement = input.At is null ? default : await ValidPlacementAsync(input.At, ct);
        if (input.At is not null && chosen.Contains(Administrator))
            throw new PiranhaCommerceValidationException("at", "An administrator can do everything everywhere, so needs no role at a location.");

        var user = new PiranhaCommerceUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = name };
        var created = await users.CreateAsync(user, input.Password ?? "");
        if (!created.Succeeded)
            throw new PiranhaCommerceValidationException(nameof(input.Password), string.Join(" ", created.Errors.Select(e => e.Description)));
        var changes = new List<AuditChange> { new("Roles", null, Join(chosen)) };
        try
        {
            if (chosen.Count > 0) Check(await users.AddToRolesAsync(user, chosen));
            if (input.At is { } at)
            {
                var added = await placement.Locations.AddAsync(user.Id, at.LocationId, placement.Roles, at.PassDown, ct);
                changes.Add(new AuditChange("Locations", null, await DescribeAsync(placement.Locations, at, added, ct)));
            }
        }
        catch
        {
            await users.DeleteAsync(user); // or a location's manager would be left with an account they cannot see
            throw;
        }

        permissions.Invalidate();
        await RecordAsync("StaffUser", email, "created", changes, ct);
        return await ToDtoAsync(user);
    }

    public async Task<StaffUserDto?> SetRolesAsync(Guid userId, IReadOnlyList<string> roleNames, CancellationToken ct = default)
    {
        if (await users.FindByIdAsync(userId.ToString()) is not { } user || !await rules.SeesAsync(userId, ct)) return null;
        var chosen = await ValidRolesAsync(roleNames, nameof(roleNames));
        var current = (await users.GetRolesAsync(user)).ToList();
        caller.EnsureMayManage(current.Contains(Administrator) || chosen.Contains(Administrator));
        await rules.EnsureMayGiveEverywhereAsync(current.Except(chosen).Concat(chosen.Except(current)), ct);

        if (current.Contains(Administrator) && !chosen.Contains(Administrator) && user.Active)
            await EnsureAnotherAdministratorAsync(user);
        await EnsureCallerKeepsStaffAsync(user, current, chosen);

        var changed = await ApplyRolesAsync(user, current, chosen);
        permissions.Invalidate();
        if (changed) await RecordAsync("StaffUser", user.Email ?? userId.ToString(), "changed", [new AuditChange("Roles", Join(current), Join(chosen))], ct);
        return await ToDtoAsync(user);
    }

    public async Task<StaffUserDto?> GetStaffAsync(Guid userId, CancellationToken ct = default) =>
        await users.FindByIdAsync(userId.ToString()) is { } user && !IsServiceAccount(user) && await rules.SeesAsync(userId, ct) ? await ToDtoAsync(user) : null;

    public async Task<StaffUserDto?> UpdateStaffAsync(Guid userId, StaffUserUpdate input, CancellationToken ct = default)
    {
        if (await users.FindByIdAsync(userId.ToString()) is not { } user || IsServiceAccount(user) || !await rules.SeesAsync(userId, ct)) return null;

        // Check everything before saving anything, so a refusal never leaves half a change behind.
        var email = await ValidEmailAsync(input.Email, user.Id);
        var name = ValidName(input.DisplayName);
        var chosen = await ValidRolesAsync(input.Roles ?? [], nameof(input.Roles));
        var current = (await users.GetRolesAsync(user)).ToList();
        caller.EnsureMayManage(current.Contains(Administrator) || chosen.Contains(Administrator));
        if (user.Email != email || user.DisplayName != name || user.Active != input.Active) await rules.EnsureMayChangeAccountAsync(user, ct);
        await rules.EnsureMayGiveEverywhereAsync(current.Except(chosen).Concat(chosen.Except(current)), ct);
        if (user.Active && !input.Active) EnsureNotSwitchingSelfOff(user);
        if (user.Active && current.Contains(Administrator) && (!input.Active || !chosen.Contains(Administrator)))
            await EnsureAnotherAdministratorAsync(user);
        await EnsureCallerKeepsStaffAsync(user, current, chosen);

        var changes = new List<AuditChange>();
        var emailChanged = !string.Equals(user.Email, email, StringComparison.Ordinal);
        if (emailChanged) changes.Add(new AuditChange("Email", user.Email, email));
        if (user.DisplayName != name) changes.Add(new AuditChange("Name", user.DisplayName, name));
        if (user.Active != input.Active) changes.Add(new AuditChange("Active", user.Active.ToString(), input.Active.ToString()));

        if (changes.Count > 0)
        {
            user.DisplayName = name;
            user.Active = input.Active;
            if (emailChanged)
            {
                user.Email = user.UserName = email;
                Check(await users.UpdateSecurityStampAsync(user)); // saves, and marks sign-ins made under the old address as out of date
            }
            else Check(await users.UpdateAsync(user));
        }
        if (await ApplyRolesAsync(user, current, chosen)) changes.Add(new AuditChange("Roles", Join(current), Join(chosen)));

        permissions.Invalidate();
        if (changes.Count > 0) await RecordAsync("StaffUser", email, "changed", changes, ct);
        return await ToDtoAsync(user);
    }

    public async Task<StaffUserDto?> SetActiveAsync(Guid userId, bool active, CancellationToken ct = default)
    {
        if (await users.FindByIdAsync(userId.ToString()) is not { } user || !await rules.SeesAsync(userId, ct)) return null;
        if (user.Active == active) return await ToDtoAsync(user);
        await rules.EnsureMayChangeAccountAsync(user, ct);
        if (!active) EnsureNotSwitchingSelfOff(user);
        if (!active && await users.IsInRoleAsync(user, Administrator)) await EnsureAnotherAdministratorAsync(user);

        user.Active = active;
        Check(await users.UpdateAsync(user));
        permissions.Invalidate();
        await RecordAsync("StaffUser", user.Email ?? userId.ToString(), "changed", [new AuditChange("Active", (!active).ToString(), active.ToString())], ct);
        return await ToDtoAsync(user);
    }

    public async Task<StaffUserDto?> SetPasswordAsync(Guid userId, string password, CancellationToken ct = default)
    {
        // Never an API key's account: a password would turn it into a sign-in that is not asked for two-factor.
        if (await users.FindByIdAsync(userId.ToString()) is not { } user || IsServiceAccount(user) || !await rules.SeesAsync(userId, ct)) return null;
        if (user.Id == caller.UserId) throw new PiranhaCommerceConflictException("Change your own password under My account.");
        await rules.EnsureMayChangeAccountAsync(user, ct);

        // Check before changing anything, so a password that is too weak leaves the old one working.
        var problems = new List<string>();
        foreach (var validator in users.PasswordValidators)
            problems.AddRange((await validator.ValidateAsync(users, user, password ?? "")).Errors.Select(e => e.Description));
        if (problems.Count > 0) throw new PiranhaCommerceValidationException(nameof(password), string.Join(" ", problems));

        user.PasswordHash = users.PasswordHasher.HashPassword(user, password!);
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        Check(await users.UpdateSecurityStampAsync(user));
        await RecordAsync("StaffUser", user.Email ?? userId.ToString(), "password set", [new AuditChange("Password", null, "Set")], ct);
        return await ToDtoAsync(user);
    }

    public async Task<StaffUserDto?> ResetTwoFactorAsync(Guid userId, CancellationToken ct = default)
    {
        if (await users.FindByIdAsync(userId.ToString()) is not { } user || !await rules.SeesAsync(userId, ct)) return null;
        if (!user.TwoFactorEnabled) return await ToDtoAsync(user);
        await rules.EnsureMayChangeAccountAsync(user, ct);
        Check(await users.SetTwoFactorEnabledAsync(user, false));
        permissions.Invalidate(); // with two-factor compulsory they must set it up again at once
        await users.ResetAuthenticatorKeyAsync(user);
        await users.RemoveAuthenticationTokenAsync(user, "[AspNetUserStore]", "RecoveryCodes");
        await RecordAsync("StaffUser", user.Email ?? userId.ToString(), "two-factor reset", [new AuditChange("TwoFactor", "On", "Off")], ct);
        return await ToDtoAsync(user);
    }

    private void EnsureNotSwitchingSelfOff(PiranhaCommerceUser user)
    {
        if (user.Id == caller.UserId) throw new PiranhaCommerceConflictException("You cannot switch yourself off. Ask another administrator to do it.");
    }

    private async Task EnsureCallerKeepsStaffAsync(PiranhaCommerceUser user, List<string> current, List<string> chosen)
    {
        if (user.Id == caller.UserId && await ManagesStaffAsync(current) && !await ManagesStaffAsync(chosen))
            throw new PiranhaCommerceConflictException("That would stop you managing staff. Ask another person who manages staff to change your roles.");
    }

    private async Task<bool> ApplyRolesAsync(PiranhaCommerceUser user, List<string> current, List<string> chosen)
    {
        var remove = current.Except(chosen).ToList();
        var add = chosen.Except(current).ToList();
        if (remove.Count > 0) Check(await users.RemoveFromRolesAsync(user, remove));
        if (add.Count > 0) Check(await users.AddToRolesAsync(user, add));
        return remove.Count + add.Count > 0;
    }

    private async Task<string> ValidEmailAsync(string? value, Guid? ownerId)
    {
        var email = (value ?? "").Trim();
        if (email.Length is 0 or > 256 || !email.Contains('@')) throw new PiranhaCommerceValidationException(nameof(StaffUserInput.Email), "Enter an email address.");
        // An address in this domain marks an API key's account, which is not asked for two-factor and is not listed as a person.
        if (email.EndsWith(ApiKeyFormat.ServiceDomain, StringComparison.OrdinalIgnoreCase))
            throw new PiranhaCommerceValidationException(nameof(StaffUserInput.Email), "That address is kept for API keys. Use the person's own address.");
        if (await users.FindByEmailAsync(email) is { } other && other.Id != ownerId)
            throw new PiranhaCommerceValidationException(nameof(StaffUserInput.Email), "There is already someone with that email address.");
        return email;
    }

    private static string? ValidName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var name = value.Trim();
        if (name.Length > 100) throw new PiranhaCommerceValidationException(nameof(StaffUserInput.DisplayName), "A name can be at most 100 characters.");
        return name;
    }

    /// <summary>Refuses to take "manage staff" out of a role when that role is the only thing giving it to the caller.</summary>
    private async Task EnsureCallerKeepsStaffAsync(string roleLosingIt)
    {
        if (caller.UserId is not { } id || await users.FindByIdAsync(id.ToString()) is not { } self) return;
        var mine = await users.GetRolesAsync(self);
        if (mine.Contains(roleLosingIt) && await ManagesStaffAsync(mine) && !await ManagesStaffAsync(mine.Where(r => r != roleLosingIt)))
            throw new PiranhaCommerceConflictException("That would stop you managing staff, because this role is what lets you. Ask another person who manages staff to change it.");
    }

    private async Task<bool> ManagesStaffAsync(IEnumerable<string> roleNames)
    {
        foreach (var name in roleNames)
        {
            if (name == Administrator) return true;
            if (await roles.FindByNameAsync(name) is { } role &&
                (await roles.GetClaimsAsync(role)).Any(c => c.Type == StaffPermissionService.ClaimType && c.Value == Permissions.StaffManage)) return true;
        }
        return false;
    }

    /// <summary>Someone must always be able to run the shop: refuse a change that would leave no active administrator.</summary>
    private async Task EnsureAnotherAdministratorAsync(PiranhaCommerceUser leaving)
    {
        var others = (await users.GetUsersInRoleAsync(Administrator)).Where(u => u.Active && u.Id != leaving.Id && !IsServiceAccount(u)).ToList(); // a key is not a person who can sign in
        if (others.Count == 0) throw new PiranhaCommerceConflictException("There must always be at least one active administrator. Make someone else an administrator first.");
    }

    private static bool IsServiceAccount(PiranhaCommerceUser u) => u.Email?.EndsWith(ApiKeyFormat.ServiceDomain, StringComparison.OrdinalIgnoreCase) == true;

    private async Task<List<string>> ValidRolesAsync(IReadOnlyList<string> names, string field)
    {
        var chosen = new List<string>();
        foreach (var name in names.Distinct(StringComparer.Ordinal))
        {
            if (await roles.FindByNameAsync(name) is not { } role) throw new PiranhaCommerceValidationException(field, $"There is no role called \"{name}\".");
            chosen.Add(role.Name!);
        }
        return chosen;
    }

    private async Task<StaffRoleDto> ToDtoAsync(PiranhaCommerceRole role)
    {
        var name = role.Name!;
        var keys = (await roles.GetClaimsAsync(role)).Where(c => c.Type == StaffPermissionService.ClaimType).Select(c => c.Value).OrderBy(k => k, StringComparer.Ordinal).ToList();
        var members = (await users.GetUsersInRoleAsync(name)).Count;
        return new StaffRoleDto(name, name == Administrator, name == Administrator ? [] : keys, members);
    }

    private async Task<StaffUserDto> ToDtoAsync(PiranhaCommerceUser user)
    {
        var names = (await users.GetRolesAsync(user)).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        return new StaffUserDto(user.Id, user.Email ?? "", user.DisplayName, user.Active, names.Contains(Administrator), names, user.TwoFactorEnabled,
            await rules.MayChangeAccountAsync(user), await rules.ManagesEverywhereAsync());
    }

    private async Task RecordAsync(string entityType, string id, string what, IReadOnlyList<AuditChange> changes, CancellationToken ct)
    {
        if (Trail is { } trail) await trail.RecordUpdateAsync(entityType, id, $"{entityType} {id} {what}", changes, ct);
    }

    private static string Join(IEnumerable<string> keys) => string.Join(", ", keys.OrderBy(k => k, StringComparer.Ordinal));

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new PiranhaCommerceConflictException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
