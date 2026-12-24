namespace PiranhaCommerce.Catalog;

public sealed record StockTransferLineDto(Guid ProductId, string ProductName, string? Sku, decimal QuantitySent, decimal? QuantityReceived);
