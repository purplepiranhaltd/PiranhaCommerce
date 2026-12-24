using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace PiranhaCommerce.Core.Identity;

/// <summary>
/// Works out what a signed-in person may do, from the database and not from their token: the roles on a token are only as fresh as the token,
/// so a removed permission would otherwise last until it expired. Answers are kept for a few seconds, and dropped at once when roles change
/// in this process; another instance sees a change within <see cref="Lifetime"/>.
/// </summary>
public sealed class StaffPermissionService(IServiceScopeFactory scopes, PermissionCatalog catalog, IOptions<StaffSecurityOptions> security)
{
    /// <summary>The claim type a role's permissions are stored under (the standard Identity role claims table).</summary>
    public const string ClaimType = "permission";

    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(15);

    private readonly ConcurrentDictionary<Guid, (DateTimeOffset At, StaffAccess Access)> _cache = new();

    public PermissionCatalog Catalog => catalog;

    /// <summary>Forget what is known, so the next question reads the database. Call after changing roles or who holds them.</summary>
    public void Invalidate() => _cache.Clear();

    public async Task<bool> HasAsync(ClaimsPrincipal user, string key, CancellationToken ct = default) =>
        (await GetAsync(user, ct)).Has(key);

    public async Task<StaffAccess> GetAsync(ClaimsPrincipal principal, CancellationToken ct = default)
    {
        if (principal.Identity?.IsAuthenticated != true || UserId(principal) is not { } id) return StaffAccess.None;
        return await ForUserAsync(id, ct);
    }

    /// <summary>What the person with this id may do, for rules applied where there is an id and no signed-in principal.</summary>
    public async Task<StaffAccess> ForUserAsync(Guid id, CancellationToken ct = default)
    {
        if (_cache.TryGetValue(id, out var hit) && DateTimeOffset.UtcNow - hit.At < Lifetime) return hit.Access;

        var access = await LoadAsync(id, ct);
        _cache[id] = (DateTimeOffset.UtcNow, access);
        return access;
    }

    public static Guid? UserId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    private async Task<StaffAccess> LoadAsync(Guid id, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PiranhaCommerceUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<PiranhaCommerceRole>>();

        var user = await users.FindByIdAsync(id.ToString());
        if (user is null || !user.Active) return StaffAccess.None;

        // Two-factor is compulsory for people (an API key is not one): until it is set up, they may only sign in and set it up.
        if (security.Value.RequireTwoFactor && !user.TwoFactorEnabled && user.Email?.EndsWith(ApiKeyFormat.ServiceDomain, StringComparison.OrdinalIgnoreCase) != true)
            return new StaffAccess(false, new HashSet<string>()) { SignedIn = true, TwoFactorSetupRequired = true };

        var names = await users.GetRolesAsync(user);
        if (names.Contains(PiranhaCommerceRoles.Administrator)) return new StaffAccess(true, new HashSet<string>()) { SignedIn = true };

        var grants = scope.ServiceProvider.GetService<IStaffLocationGrants>() is { } source
            ? await source.GetAsync(id, names.ToList(), ct)
            : StaffGrants.Unlimited;

        var held = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal); // by role name, with implied permissions
        async Task<HashSet<string>> OfAsync(IEnumerable<string> roleNames)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in roleNames)
            {
                if (!held.TryGetValue(name, out var keys))
                    held[name] = keys = await roles.FindByNameAsync(name) is { } role
                        ? catalog.Expand((await roles.GetClaimsAsync(role)).Where(c => c.Type == ClaimType).Select(c => c.Value))
                        : [];
                result.UnionWith(keys);
            }
            return result;
        }
        bool PerLocation(string key) => catalog.Find(key)?.PerLocation == true;

        var business = await OfAsync(names);
        var listedEverywhere = await OfAsync(grants.EverywhereRoles);
        var everywhere = listedEverywhere.Where(PerLocation).ToHashSet(StringComparer.Ordinal);
        // Managing staff from a whole-business role is never narrowed: the "everywhere" choice is about stock work.
        if (business.Contains(Identity.Permissions.StaffManage)) everywhere.Add(Identity.Permissions.StaffManage);
        if (grants.BusinessRolesEverywhere) everywhere.UnionWith(business.Where(PerLocation));
        else business.RemoveWhere(PerLocation);
        var whole = catalog.Expand(everywhere);
        whole.UnionWith(business.Where(k => !PerLocation(k)));

        var at = new Dictionary<Guid, IReadOnlySet<string>>();
        var listedAt = new Dictionary<Guid, IReadOnlySet<string>>();
        foreach (var (location, roleNames) in grants.RolesAt)
        {
            var listed = await OfAsync(roleNames);
            listed.UnionWith(listedEverywhere);
            listedAt[location] = listed;
            var here = listed.Where(PerLocation).ToHashSet(StringComparer.Ordinal);
            if (here.Count > 0) at[location] = here;
        }
        var listedBelow = new Dictionary<Guid, IReadOnlySet<string>>();
        foreach (var (location, roleNames) in grants.RolesBelow)
        {
            var listed = await OfAsync(roleNames);
            listed.UnionWith(listedEverywhere);
            listedBelow[location] = listed;
        }

        // A role given at a location grants its per-location permissions there, plus what those imply (so someone who counts stock can open the
        // product). Anything else in the role counts only when the role is held for the whole business.
        business.UnionWith(catalog.Expand(everywhere.Concat(at.Values.SelectMany(v => v))));
        return new StaffAccess(false, business) { SignedIn = true, Everywhere = everywhere, AtLocations = at, Whole = whole, ListedAt = listedAt, ListedBelow = listedBelow };
    }
}
