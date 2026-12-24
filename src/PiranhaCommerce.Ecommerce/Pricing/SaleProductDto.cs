namespace PiranhaCommerce.Ecommerce;

public sealed record SaleProductDto(Guid ProductId, string Name, string? Sku, decimal RegularPrice, decimal? Price);
