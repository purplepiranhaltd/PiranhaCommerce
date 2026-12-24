namespace PiranhaCommerce.Core.Identity;

public sealed record StaffRoleInput(string Name, IReadOnlyList<string>? Permissions);
