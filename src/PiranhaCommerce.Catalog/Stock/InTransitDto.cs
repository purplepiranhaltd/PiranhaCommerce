namespace PiranhaCommerce.Catalog;

/// <summary>Stock that has left one location and not yet arrived at another, summed over the transfers still in transit.</summary>
public sealed record InTransitDto(Guid ProductId, string ProductName, string? Sku, Guid FromLocationId, string FromCode, Guid ToLocationId, string ToCode, decimal Quantity);
