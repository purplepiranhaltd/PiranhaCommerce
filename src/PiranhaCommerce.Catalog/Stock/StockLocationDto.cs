namespace PiranhaCommerce.Catalog;

/// <param name="IsDefault">The root of the tree, used whenever a caller names no location.</param>
/// <param name="ParentId">The location this one is inside; null only for the root.</param>
public sealed record StockLocationDto(Guid Id, string Code, string Name, bool Active, bool IsDefault, Guid? ParentId = null, bool HoldsStock = true, string? Postcode = null);
