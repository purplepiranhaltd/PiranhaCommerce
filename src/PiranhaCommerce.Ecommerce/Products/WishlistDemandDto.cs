namespace PiranhaCommerce.Ecommerce;

/// <summary>For staff: how many wishlists a product is on.</summary>
public sealed record WishlistDemandDto(Guid ProductId, string Name, string? Sku, int Wishlists);
