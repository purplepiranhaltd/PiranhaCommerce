namespace PiranhaCommerce.Catalog;

/// <param name="Inherited">True for a variant: it shows its parent's values, which can only be changed on the parent.</param>
/// <param name="ValueIds">The values the product has.</param>
public sealed record ProductSpecsDto(Guid ProductId, bool Inherited, IReadOnlyList<Guid> ValueIds, IReadOnlyList<ProductSpecGroupDto> Groups);
