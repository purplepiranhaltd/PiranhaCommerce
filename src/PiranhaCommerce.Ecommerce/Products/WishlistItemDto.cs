namespace PiranhaCommerce.Ecommerce;

/// <param name="Price">What this shopper pays now (a sale, their group price and so on); <paramref name="PriceWhenAdded"/> is what they would have paid when they saved it.</param>
/// <param name="Available">True while the product is on sale and in stock where online orders take it from.</param>
/// <param name="Published">False when the product has been taken off sale since it was saved.</param>
public sealed record WishlistItemDto(
    Guid ProductId, string Name, string? Sku, string? Slug, decimal Price, decimal RegularPrice, decimal PriceWhenAdded, bool Published, bool Available, DateTimeOffset AddedUtc, ShopImageDto? Image);
