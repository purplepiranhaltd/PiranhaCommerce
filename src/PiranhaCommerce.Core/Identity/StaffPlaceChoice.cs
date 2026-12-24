namespace PiranhaCommerce.Core.Identity;

/// <summary>A location the caller manages staff at, with the roles they may give there.</summary>
public sealed record StaffPlaceChoice(Guid LocationId, string Code, string Name, int Depth, IReadOnlyList<string> Roles, bool CanPassDown);
