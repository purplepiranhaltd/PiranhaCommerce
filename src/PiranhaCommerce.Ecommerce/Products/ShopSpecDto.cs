namespace PiranhaCommerce.Ecommerce;

/// <summary>One line of a product's specification table: an attribute and the values the product has.</summary>
public sealed record ShopSpecDto(string Name, string Slug, IReadOnlyList<string> Values);
