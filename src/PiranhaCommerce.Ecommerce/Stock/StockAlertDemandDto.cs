namespace PiranhaCommerce.Ecommerce;

public sealed record StockAlertDemandDto(Guid ProductId, string Name, string? Sku, int Waiting, decimal InStock);
