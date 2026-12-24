namespace PiranhaCommerce.Catalog;

/// <param name="Inherited">True when the product is a variant with no pictures of its own, so these are its parent's.</param>
public sealed record ProductImagesDto(Guid ProductId, bool Inherited, IReadOnlyList<ProductImageDto> Images);
