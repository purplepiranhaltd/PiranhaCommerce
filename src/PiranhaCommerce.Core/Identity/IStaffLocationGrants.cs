namespace PiranhaCommerce.Core.Identity;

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
