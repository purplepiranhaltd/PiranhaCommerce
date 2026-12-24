namespace PiranhaCommerce.Catalog;

public sealed record ProductSpecGroupDto(Guid AttributeId, string Name, string Slug, IReadOnlyList<SpecValueRefDto> Values);
