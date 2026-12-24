namespace PiranhaCommerce.Catalog;

public sealed record StaffLocationsDto(Guid UserId, string Email, string? DisplayName, bool Active, IReadOnlyList<Guid> LocationIds);
