namespace PiranhaCommerce.Ecommerce;

/// <summary>A cheaper unit price a shopper gets by buying more.</summary>
public sealed record ShopperPriceBreakDto(int MinQuantity, decimal UnitPrice, decimal? UnitPriceIncludingTax = null);
