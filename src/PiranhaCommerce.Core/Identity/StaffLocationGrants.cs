namespace PiranhaCommerce.Core.Identity;

/// <summary>Where a person's roles apply, as supplied by the package that has locations.</summary>
/// <param name="BusinessRolesEverywhere">The per-location permissions of their whole-business roles apply at every location.</param>
/// <param name="EverywhereRoles">Other roles whose per-location permissions apply at every location.</param>
/// <param name="RolesAt">Roles held at particular locations, with anything passed down from above already added.</param>
public sealed record StaffGrants(bool BusinessRolesEverywhere, IReadOnlyList<string> EverywhereRoles, IReadOnlyDictionary<Guid, IReadOnlyList<string>> RolesAt)
{
    /// <summary>Not limited by location in any way.</summary>
    public static readonly StaffGrants Unlimited = new(true, [], new Dictionary<Guid, IReadOnlyList<string>>());
}

/// <summary>Implemented by a package that has locations. Without one, every role applies everywhere.</summary>
public interface IStaffLocationGrants
{
    /// <param name="userId">The person.</param>
    /// <param name="businessRoles">The roles they hold for the whole business.</param>
    Task<StaffGrants> GetAsync(Guid userId, IReadOnlyList<string> businessRoles, CancellationToken ct = default);

    /// <summary>How many people hold the role at some location.</summary>
    Task<int> CountRoleHoldersAsync(Guid roleId, CancellationToken ct = default);
}