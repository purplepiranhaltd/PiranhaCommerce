namespace PiranhaCommerce.Catalog;

/// <param name="Inherited">True for a variant: it shows its parent's tags, which can only be changed on the parent.</param>
public sealed record ProductTagsDto(Guid ProductId, bool Inherited, IReadOnlyList<TagRefDto> Tags);
