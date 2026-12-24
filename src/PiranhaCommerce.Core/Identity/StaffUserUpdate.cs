namespace PiranhaCommerce.Core.Identity;

/// <summary>Everything about a person that can be changed after they are added. The email address is also what they sign in with.</summary>
public sealed record StaffUserUpdate(string Email, string? DisplayName, IReadOnlyList<string> Roles, bool Active);
