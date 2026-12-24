namespace PiranhaCommerce.Ecommerce;

/// <param name="Key">The query name the facet's values are sent in (<c>brand</c>, or <c>spec</c> for every specification attribute).</param>
/// <param name="Attribute">For a specification facet, the attribute's slug (its values' keys are <c>attribute:value</c>). Empty for the brand facet.</param>
public sealed record ShopFacetDto(string Key, string Name, IReadOnlyList<ShopFacetValueDto> Values, string? Attribute = null);
