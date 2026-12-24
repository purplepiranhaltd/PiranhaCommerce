namespace PiranhaCommerce.Core.Identity;

/// <param name="Name">The role's name; also its identity.</param>
/// <param name="IsAdministrator">The built-in role that holds every permission. It cannot be edited or deleted.</param>
/// <param name="Permissions">Permission keys held directly. Empty for Administrator, which holds them all.</param>
/// <param name="Members">How many staff are in the role.</param>
/// <param name="CanGive">Whether the person asking may give this role for the whole business.</param>
public sealed record StaffRoleDto(string Name, bool IsAdministrator, IReadOnlyList<string> Permissions, int Members, bool CanGive = true);
