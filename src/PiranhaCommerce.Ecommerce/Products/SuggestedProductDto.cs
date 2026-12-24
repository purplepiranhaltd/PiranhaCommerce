namespace PiranhaCommerce.Ecommerce;

/// <param name="Price">What this shopper pays now (a sale, their group price and so on); <paramref name="RegularPrice"/> is the usual price.</param>
/// <param name="Available">True while the product can be bought now: in stock where online orders take it from.</param>
public sealed record SuggestedProductDto(Guid ProductId, string Name, string? Sku, string? Slug, decimal Price, decimal RegularPrice, bool Available, ShopImageDto? Image);
