namespace PiranhaCommerce.Catalog;

public sealed record CategoryDto(
    Guid Id, string Name, string? Description, Guid? ParentId, int DisplayOrder, bool Active,
    DateTimeOffset CreatedUtc, DateTimeOffset? UpdatedUtc, string? Slug = null, string? MetaTitle = null, string? MetaDescription = null);
