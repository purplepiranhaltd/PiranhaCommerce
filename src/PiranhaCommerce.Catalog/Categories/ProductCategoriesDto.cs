namespace PiranhaCommerce.Catalog;

public sealed record ProductCategoriesDto(Guid ProductId, IReadOnlyList<Guid> CategoryIds);
