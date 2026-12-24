namespace PiranhaCommerce.Ecommerce;

/// <summary>What shoppers see: only products on sale.</summary>
public sealed record SuggestionsDto(IReadOnlyList<SuggestedProductDto> Related, IReadOnlyList<SuggestedProductDto> CrossSell);
