namespace PiranhaCommerce.Catalog;

/// <summary>Quantity at one location. <see cref="Quantity"/> on <see cref="StockLevelDto"/> is the total across locations.</summary>
public sealed record StockLocationLevelDto(Guid LocationId, string LocationCode, string LocationName, decimal Quantity);
