namespace PiranhaCommerce.Core.Identity;

/// <summary>Where a person's roles apply, as supplied by the package that has locations.</summary>
/// <param name="BusinessRolesEverywhere">The per-location permissions of their whole-business roles apply at every location.</param>
/// <param name="EverywhereRoles">Other roles whose per-location permissions apply at every location.</param>
/// <param name="RolesAt">Roles held at particular locations, with anything passed down from above already added.</param>
/// <param name="RolesBelow">Of those, the roles that also reach everything inside each location.</param>
public sealed record StaffGrants(
    bool BusinessRolesEverywhere, IReadOnlyList<string> EverywhereRoles,
    IReadOnlyDictionary<Guid, IReadOnlyList<string>> RolesAt, IReadOnlyDictionary<Guid, IReadOnlyList<string>> RolesBelow)
{
    /// <summary>Not limited by location in any way.</summary>
    public static readonly StaffGrants Unlimited =
        new(true, [], new Dictionary<Guid, IReadOnlyList<string>>(), new Dictionary<Guid, IReadOnlyList<string>>());
}

/// <summary>One role a person has been given at one location.</summary>
public sealed record StaffPlacement(Guid UserId, Guid LocationId, string Role, bool PassDown);

/// <summary>A location, for choosing where to give a role. In tree order; <paramref name="Depth"/> is 0 for the top.</summary>
public sealed record StaffPlace(Guid Id, string Code, string Name, int Depth, bool Active);

/// <summary>Implemented by a package that has locations. Without one, every role applies everywhere.</summary>
public interface IStaffLocationGrants
{
    /// <param name="userId">The person.</param>
    /// <param name="businessRoles">The roles they hold for the whole business.</param>
    Task<StaffGrants> GetAsync(Guid userId, IReadOnlyList<string> businessRoles, CancellationToken ct = default);

    /// <summary>The roles given at locations, for one person or (with no id) for everybody.</summary>
    Task<IReadOnlyList<StaffPlacement>> ListPlacementsAsync(Guid? userId, CancellationToken ct = default);

    /// <summary>Every location, in tree order.</summary>
    Task<IReadOnlyList<StaffPlace>> ListPlacesAsync(CancellationToken ct = default);

    /// <summary>Gives roles at a location, leaving everything else the person has as it is. Returns the roles that were not already there.</summary>
    Task<IReadOnlyList<string>> AddAsync(Guid userId, Guid locationId, IReadOnlyList<string> roles, bool passDown, CancellationToken ct = default);

    /// <summary>How many people hold the role at some location.</summary>
    Task<int> CountRoleHoldersAsync(Guid roleId, CancellationToken ct = default);
}