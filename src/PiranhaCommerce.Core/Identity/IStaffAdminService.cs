namespace PiranhaCommerce.Core.Identity;

/// <summary>Staff, their roles and what each role may do. The admin and the API both use it, so both keep the same rules.</summary>
public interface IStaffAdminService
{
    Task<IReadOnlyList<StaffRoleDto>> ListRolesAsync(CancellationToken ct = default);

    Task<StaffRoleDto?> GetRoleAsync(string name, CancellationToken ct = default);

    /// <summary>
    /// Creates the role, or when <paramref name="existingName"/> is given, changes that role (and may rename it). Refused when it would stop
    /// the caller managing staff (see <see cref="StaffCaller"/>), or add a permission they do not hold themselves.
    /// </summary>
    [RequiresPermission(Permissions.StaffManageEverywhere)]
    Task<StaffRoleDto> SaveRoleAsync(StaffRoleInput input, string? existingName = null, CancellationToken ct = default);

    /// <summary>False when there is no such role. Refused while anyone is in it, and always for Administrator.</summary>
    [RequiresPermission(Permissions.StaffManageEverywhere)]
    Task<bool> DeleteRoleAsync(string name, CancellationToken ct = default);

    /// <summary>The people the caller may see (see <see cref="StaffRules"/>).</summary>
    Task<IReadOnlyList<StaffUserDto>> ListStaffAsync(CancellationToken ct = default);

    /// <summary>Where the caller may give roles. Empty when the shop has no locations package.</summary>
    Task<IReadOnlyList<StaffPlaceChoice>> ListPlaceChoicesAsync(CancellationToken ct = default);

    /// <summary>
    /// Gives someone who already works for the business a role at a location, found by their email address, so that a manager can bring in a
    /// person they cannot otherwise see. Only for someone who is switched on and already has a role somewhere. Returns their id.
    /// </summary>
    [RequiresPermission(Permissions.StaffManage)]
    Task<Guid> AddToLocationAsync(string email, StaffPlacementInput at, CancellationToken ct = default);

    /// <summary>One person. Null when there is no such person (an API key's account is not one).</summary>
    Task<StaffUserDto?> GetStaffAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Changes a person's details, roles and whether they are on, all or nothing: the same rules as <see cref="SetRolesAsync"/> and
    /// <see cref="SetActiveAsync"/> are checked before anything is saved. Null when there is no such person.
    /// </summary>
    [RequiresPermission(Permissions.StaffManage)]
    Task<StaffUserDto?> UpdateStaffAsync(Guid userId, StaffUserUpdate input, CancellationToken ct = default);

    [RequiresPermission(Permissions.StaffManage)]
    Task<StaffUserDto> CreateStaffAsync(StaffUserInput input, CancellationToken ct = default);

    /// <summary>
    /// Replaces the person's roles. Nobody may give up their own right to manage staff (see <see cref="StaffCaller"/>). Null when there is no
    /// such person.
    /// </summary>
    [RequiresPermission(Permissions.StaffManage)]
    Task<StaffUserDto?> SetRolesAsync(Guid userId, IReadOnlyList<string> roles, CancellationToken ct = default);

    /// <summary>
    /// Gives someone else a new password, for one that is forgotten, and lifts any lockout. Nobody may set their own this way (they change it with
    /// <see cref="IStaffSecurityService.ChangePasswordAsync"/>, which asks for the current one). Null when there is no such person.
    /// </summary>
    [RequiresPermission(Permissions.StaffManage)]
    Task<StaffUserDto?> SetPasswordAsync(Guid userId, string password, CancellationToken ct = default);

    /// <summary>
    /// Turns off someone's two-factor sign-in, for a lost or replaced phone. They sign in with their password and can set it up again. An administrator
    /// cannot read or set anyone's codes. Null when there is no such person.
    /// </summary>
    [RequiresPermission(Permissions.StaffManage)]
    Task<StaffUserDto?> ResetTwoFactorAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Switches a person on or off. Someone who is off cannot sign in and holds no permission at once, so nobody may switch themselves off
    /// (see <see cref="StaffCaller"/>). Null when there is no such person.
    /// </summary>
    [RequiresPermission(Permissions.StaffManage)]
    Task<StaffUserDto?> SetActiveAsync(Guid userId, bool active, CancellationToken ct = default);
}
