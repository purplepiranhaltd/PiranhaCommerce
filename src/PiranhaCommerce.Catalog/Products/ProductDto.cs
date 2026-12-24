namespace PiranhaCommerce.Catalog;

public sealed record ProductDto(
    Guid Id, string Name, string? Sku, string? Description, decimal Price,
    DateTimeOffset CreatedUtc, DateTimeOffset? UpdatedUtc, string? Slug = null, string? MetaTitle = null, string? MetaDescription = null);
