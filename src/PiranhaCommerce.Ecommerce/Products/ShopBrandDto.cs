namespace PiranhaCommerce.Ecommerce;

/// <param name="ProductCount">Products on sale that carry the brand.</param>
public sealed record ShopBrandDto(Guid Id, string Name, string? Slug, string? Description, string? MetaTitle, string? MetaDescription, int ProductCount);
