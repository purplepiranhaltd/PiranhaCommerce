namespace PiranhaCommerce.Ecommerce;

/// <param name="Price">What this shopper pays. A product with variants shows its cheapest variant's price here (<paramref name="HasVariants"/> says so).</param>
/// <param name="Available">Can be bought now (a product with variants: at least one variant can).</param>
/// <param name="Left">How many are left, only when few are (so a page can say "Only 3 left").</param>
public sealed record ShopProductSummaryDto(
    Guid Id, string Name, string? Sku, string? Slug, string? Summary, ShopperPriceDto Price, bool HasVariants, bool Available, int? Left,
    ShopImageDto? Image, int ReviewCount, decimal ReviewAverage, ShopBrandRefDto? Brand = null);
