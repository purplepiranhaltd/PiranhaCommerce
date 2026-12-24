using PiranhaCommerce.Catalog;

namespace PiranhaCommerce.Ecommerce;

/// <param name="SelectedVariantId">Set when the product was asked for by one of its variants' ids.</param>
public sealed record ShopProductDto(
    Guid Id, string Name, string? Sku, string? Slug, string? Description, string? MetaTitle, string? MetaDescription, ShopperPriceDto Price, bool HasVariants,
    bool Available, int? Left, int? MinOrderQuantity, int? MaxOrderQuantity, IReadOnlyList<ShopImageDto> Images, IReadOnlyList<ShopCategoryRefDto> Categories,
    IReadOnlyList<ProductOptionDto> Options, IReadOnlyList<ShopVariantDto> Variants, ReviewSummaryDto Reviews, Guid? SelectedVariantId = null, ShopBrandRefDto? Brand = null, IReadOnlyList<ShopSpecDto>? Specs = null, IReadOnlyList<ShopTagRefDto>? Tags = null);
