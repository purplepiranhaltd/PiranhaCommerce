namespace PiranhaCommerce.Core.Identity;

public sealed record StaffPlacementInput(Guid LocationId, IReadOnlyList<string> Roles, bool PassDown = false);
