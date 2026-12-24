namespace PiranhaCommerce.Core.Identity;

/// <param name="CanChangeAccount">Whether the person asking may change this one's email, name, password, two-factor and whether they are on.</param>
/// <param name="CanChangeRoles">Whether the person asking manages staff for the whole business, and so may change these whole-business roles.</param>
/// <param name="AtLocations">In a list: roles held at locations, one line a location, as far as the person asking may see them.</param>
public sealed record StaffUserDto(
    Guid Id, string Email, string? DisplayName, bool Active, bool IsAdministrator, IReadOnlyList<string> Roles, bool TwoFactorEnabled = false,
    bool CanChangeAccount = true, bool CanChangeRoles = true, IReadOnlyList<string>? AtLocations = null);
