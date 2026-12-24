using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Web.Shop;

/// <summary>A product suggested for the basket, with its price for this shopper (tax included when a country is known).</summary>
public sealed record CrossSellItem(SuggestedProductDto Product, ShopperPriceDto? Price);
