namespace PiranhaCommerce.Catalog;

/// <param name="BusinessRolesEverywhere">The stock and order permissions of the person's whole-business roles apply at every location.</param>
/// <param name="Assignments">Roles held at particular locations.</param>
public sealed record StaffAssignmentsDto(bool BusinessRolesEverywhere, IReadOnlyList<StaffAssignmentDto> Assignments);
