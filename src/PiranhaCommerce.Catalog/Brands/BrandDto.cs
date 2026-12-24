namespace PiranhaCommerce.Catalog;

/// <param name="ProductCount">Products (not variants) that carry this brand.</param>
public sealed record BrandDto(
    Guid Id, string Name, string? Description, int DisplayOrder, bool Active, string? Slug, string? MetaTitle, string? MetaDescription,
    int ProductCount, DateTimeOffset CreatedUtc, DateTimeOffset? UpdatedUtc);
