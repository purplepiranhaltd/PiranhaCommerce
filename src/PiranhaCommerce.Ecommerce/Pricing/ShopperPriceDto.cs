namespace PiranhaCommerce.Ecommerce;

/// <summary>What one shopper pays for a product: <see cref="Price"/> is the regular price unless one of their groups gives them less.</summary>
/// <param name="SaleEndsUtc">When the price is a sale price, when that sale ends.</param>
/// <param name="TaxCountry">The destination the tax-inclusive figures are for (null when none was given and the shop has no default country).</param>
/// <param name="TaxRate">The rate that applies to this product there (0 when it is not taxed). The tax-inclusive prices are the price plus that rate, rounded to the penny. A basket or quote adds tax per line, so a total can differ from unit price times quantity by a penny: the quote is what is charged.</param>
public sealed record ShopperPriceDto(
    Guid ProductId, decimal RegularPrice, decimal Price, bool Discounted, DateTimeOffset? SaleEndsUtc = null,
    string? TaxCountry = null, decimal? TaxRate = null, decimal? PriceIncludingTax = null, decimal? RegularPriceIncludingTax = null,
    IReadOnlyList<ShopperPriceBreakDto>? Breaks = null);
