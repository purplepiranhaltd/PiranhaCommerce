namespace PiranhaCommerce.Ecommerce;

/// <summary>What staff see: every suggestion, including products that are not on sale.</summary>
public sealed record ProductRelationsDto(IReadOnlyList<ProductRelationDto> Related, IReadOnlyList<ProductRelationDto> CrossSell);
