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
