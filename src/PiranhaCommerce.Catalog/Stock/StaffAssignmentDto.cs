namespace PiranhaCommerce.Catalog;

/// <param name="LocationId">Where.</param>
/// <param name="Roles">Role names. Administrator cannot be one: it is for the whole business.</param>
/// <param name="PassDown">Also at every location inside this one.</param>
public sealed record StaffAssignmentDto(Guid LocationId, IReadOnlyList<string> Roles, bool PassDown);
