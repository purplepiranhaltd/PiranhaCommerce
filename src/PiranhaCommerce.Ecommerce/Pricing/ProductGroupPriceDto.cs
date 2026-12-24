namespace PiranhaCommerce.Ecommerce;

/// <summary>One row of a product's group prices: the group, its percentage off, a fixed price if set, and what its members actually pay.</summary>
/// <param name="DiscountPercent">The group's own percentage.</param>
/// <param name="CategoryPercent">When a category discount set for the group covers this product, its percentage, which replaces <paramref name="DiscountPercent"/> for this product.</param>
public sealed record ProductGroupPriceDto(Guid GroupId, string GroupName, decimal DiscountPercent, decimal? FixedPrice, decimal GroupPrice, decimal? CategoryPercent = null);
