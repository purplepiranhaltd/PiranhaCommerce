namespace PiranhaCommerce.Catalog;

/// <param name="ParentProductId">Set when the product is itself a variant (then <c>Options</c> and <c>Variants</c> are empty and <c>Values</c> says which it is).</param>
public sealed record ProductVariantsDto(
    Guid ProductId, Guid? ParentProductId, IReadOnlyList<ProductOptionDto> Options, IReadOnlyList<VariantDto> Variants, IReadOnlyList<VariantValueDto> Values);
