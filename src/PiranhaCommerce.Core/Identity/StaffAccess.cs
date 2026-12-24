namespace PiranhaCommerce.Core.Identity;

/// <summary>What one signed-in person may do.</summary>
public sealed class StaffAccess
{
    public static readonly StaffAccess None = new(false, new HashSet<string>());

    public StaffAccess(bool isAdministrator, IReadOnlySet<string> permissions)
    {
        IsAdministrator = isAdministrator;
        Permissions = permissions;
    }

    public bool IsAdministrator { get; }

    /// <summary>An active person is signed in, whatever their roles. Enough to reach the page where they set up two-factor sign-in.</summary>
    public bool SignedIn { get; init; }

    /// <summary>Two-factor sign-in is compulsory and this person has not set it up yet: they hold no permission until they do.</summary>
    public bool TwoFactorSetupRequired { get; init; }

    /// <summary>
    /// The permissions held through roles, with implied ones added. Empty for an administrator, who holds all of them. A per-location
    /// permission is here when it is held anywhere at all.
    /// </summary>
    public IReadOnlySet<string> Permissions { get; }

    /// <summary>Per-location permissions held at every location.</summary>
    public IReadOnlySet<string> Everywhere { get; init; } = new HashSet<string>();

    /// <summary>Per-location permissions held at particular locations.</summary>
    public IReadOnlyDictionary<Guid, IReadOnlySet<string>> AtLocations { get; init; } = new Dictionary<Guid, IReadOnlySet<string>>();

    /// <summary>Whether a per-location permission is held at this location.</summary>
    public bool HasAt(string key, Guid locationId) =>
        IsAdministrator || Everywhere.Contains(key) || (AtLocations.TryGetValue(locationId, out var here) && here.Contains(key));

    /// <summary>Whether a per-location permission is held at every location, including any added later.</summary>
    public bool HasEverywhere(string key) => IsAdministrator || Everywhere.Contains(key);

    /// <summary>Everything held for the whole business: what may be given to someone as a whole-business role.</summary>
    public IReadOnlySet<string> Whole { get; init; } = new HashSet<string>();

    /// <summary>
    /// Every permission in the roles that apply at a location, including those that do nothing there yet. Used only to decide which roles
    /// the person may give at that location.
    /// </summary>
    public IReadOnlyDictionary<Guid, IReadOnlySet<string>> ListedAt { get; init; } = new Dictionary<Guid, IReadOnlySet<string>>();

    /// <summary>As <see cref="ListedAt"/>, for the roles that also reach everything inside the location.</summary>
    public IReadOnlyDictionary<Guid, IReadOnlySet<string>> ListedBelow { get; init; } = new Dictionary<Guid, IReadOnlySet<string>>();

    public bool ManagesStaffEverywhere => HasEverywhere(Identity.Permissions.StaffManage);

    /// <summary>Whether they manage staff at the location (and, with <paramref name="andBelow"/>, at everything inside it).</summary>
    public bool ManagesStaffAt(Guid locationId, bool andBelow = false) =>
        ManagesStaffEverywhere || Holds(andBelow ? ListedBelow : ListedAt, locationId, Identity.Permissions.StaffManage);

    /// <summary>Whether they may give (or take away) a role holding these permissions for the whole business.</summary>
    public bool MayGiveEverywhere(IReadOnlySet<string> role) => IsAdministrator || (ManagesStaffEverywhere && role.All(Whole.Contains));

    /// <summary>Whether they may give (or take away) a role holding these permissions at a location. Nobody gives what they do not have there.</summary>
    public bool MayGiveAt(IReadOnlySet<string> role, Guid locationId, bool andBelow) =>
        IsAdministrator || (ManagesStaffAt(locationId, andBelow)
            && role.All(k => Whole.Contains(k) || Holds(andBelow ? ListedBelow : ListedAt, locationId, k)));

    private static bool Holds(IReadOnlyDictionary<Guid, IReadOnlySet<string>> at, Guid locationId, string key) =>
        at.TryGetValue(locationId, out var here) && here.Contains(key);

    public bool Has(string key) => key switch
    {
        Identity.Permissions.StaffManageEverywhere => ManagesStaffEverywhere,
        Identity.Permissions.OrdersViewEverywhere => HasEverywhere(Identity.Permissions.OrdersView),
        Identity.Permissions.OrdersFulfilEverywhere => HasEverywhere(Identity.Permissions.OrdersFulfil),
        Identity.Permissions.OrdersRefundEverywhere => HasEverywhere(Identity.Permissions.OrdersView) && Has(Identity.Permissions.OrdersRefund),
        Identity.Permissions.Administrator => IsAdministrator,
        Identity.Permissions.Access => IsAdministrator || Permissions.Count > 0,
        Identity.Permissions.SignedIn => SignedIn,
        _ => IsAdministrator || Permissions.Contains(key),
    };
}
