namespace PiranhaCommerce.Catalog;

/// <param name="ProductCount">Products (not variants) that have this value.</param>
public sealed record SpecValueDto(Guid Id, Guid AttributeId, string Value, string Slug, int DisplayOrder, int ProductCount);
