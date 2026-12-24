namespace PiranhaCommerce.Catalog;

/// <param name="ProductCount">Products (not variants) that have this tag.</param>
public sealed record TagDto(Guid Id, string Name, string Slug, int ProductCount, DateTimeOffset CreatedUtc, DateTimeOffset? UpdatedUtc);
