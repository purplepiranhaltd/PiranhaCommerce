namespace PiranhaCommerce.Ecommerce;

/// <param name="Key">What to send back to select it (a brand's slug, for example).</param>
/// <param name="Count">How many products match with this value chosen and every other filter as it is.</param>
public sealed record ShopFacetValueDto(string Key, string Label, int Count, bool Selected);
