namespace PiranhaCommerce.Catalog;

/// <summary>A product whose stock, across every location, is at or below a level the shop chose: it needs reordering. (<see cref="Quantity"/> is what is on hand, not counting stock in transit.)</summary>
public sealed record LowStockDto(Guid ProductId, string Name, string? Sku, decimal Quantity);
