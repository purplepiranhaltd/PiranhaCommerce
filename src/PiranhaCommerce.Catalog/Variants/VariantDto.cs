namespace PiranhaCommerce.Catalog;

public sealed record VariantDto(Guid ProductId, string Name, string? Sku, decimal Price, IReadOnlyList<VariantValueDto> Values);
