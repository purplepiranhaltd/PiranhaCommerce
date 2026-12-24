namespace PiranhaCommerce.Ecommerce;

/// <param name="ProductCount">Products on sale that have the tag.</param>
public sealed record ShopTagDto(Guid Id, string Name, string Slug, int ProductCount);
