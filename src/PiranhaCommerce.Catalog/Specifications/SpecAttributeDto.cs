namespace PiranhaCommerce.Catalog;

/// <param name="ProductCount">Products (not variants) that have any value of this attribute.</param>
public sealed record SpecAttributeDto(
    Guid Id, string Name, string Slug, int DisplayOrder, bool Filterable, IReadOnlyList<SpecValueDto> Values, int ProductCount, DateTimeOffset CreatedUtc, DateTimeOffset? UpdatedUtc);
