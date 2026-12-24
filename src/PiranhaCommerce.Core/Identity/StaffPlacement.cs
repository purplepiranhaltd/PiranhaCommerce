namespace PiranhaCommerce.Core.Identity;

/// <summary>One role a person has been given at one location.</summary>
public sealed record StaffPlacement(Guid UserId, Guid LocationId, string Role, bool PassDown);
