using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog;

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
