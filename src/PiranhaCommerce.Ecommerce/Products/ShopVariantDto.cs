using PiranhaCommerce.Catalog;

namespace PiranhaCommerce.Ecommerce;

/// <param name="Images">The variant's own pictures. Empty means use the product's.</param>
public sealed record ShopVariantDto(
    Guid ProductId, string Name, string? Sku, IReadOnlyList<VariantValueDto> Values, ShopperPriceDto Price, bool Available, int? Left, IReadOnlyList<ShopImageDto> Images);
