namespace PiranhaCommerce.Ecommerce;

public sealed record ShopCategoryDto(
    Guid Id, string Name, string? Slug, string? Description, string? MetaTitle, string? MetaDescription, int ProductCount, IReadOnlyList<ShopCategoryDto> Children);
