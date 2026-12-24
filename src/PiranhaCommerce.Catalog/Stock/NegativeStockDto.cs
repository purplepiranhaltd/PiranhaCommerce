namespace PiranhaCommerce.Catalog;

/// <summary>A product that currently has less than nothing at a location: a recount is needed.</summary>
public sealed record NegativeStockDto(
    Guid ProductId, string ProductName, string? Sku, Guid LocationId, string LocationCode, string LocationName, decimal Quantity);
