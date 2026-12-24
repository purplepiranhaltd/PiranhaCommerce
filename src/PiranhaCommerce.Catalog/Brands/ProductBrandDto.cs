namespace PiranhaCommerce.Catalog;

/// <param name="Inherited">True for a variant: it shows its parent's brand, and the brand can only be changed on the parent.</param>
public sealed record ProductBrandDto(Guid ProductId, Guid? BrandId, string? BrandName, bool Inherited);
