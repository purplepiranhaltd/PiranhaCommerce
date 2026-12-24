namespace PiranhaCommerce.Core.Identity;

/// <param name="At">Roles at a location. Someone who manages staff only at a location must give this, and no whole-business roles.</param>
public sealed record StaffUserInput(string Email, string? DisplayName, string Password, IReadOnlyList<string>? Roles, StaffPlacementInput? At = null);
