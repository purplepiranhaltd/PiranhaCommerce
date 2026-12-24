namespace PiranhaCommerce.Catalog;

/// <param name="InTransit">Stock sent on a transfer and not yet received. It is in none of the location quantities and not in <paramref name="Quantity"/>.</param>
public sealed record StockLevelDto(Guid ProductId, decimal Quantity, IReadOnlyList<StockLocationLevelDto> Locations, decimal InTransit = 0m);
