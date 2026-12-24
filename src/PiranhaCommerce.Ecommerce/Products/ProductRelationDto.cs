namespace PiranhaCommerce.Ecommerce;

public sealed record ProductRelationDto(Guid ProductId, string Name, string? Sku, decimal Price, bool Published);
