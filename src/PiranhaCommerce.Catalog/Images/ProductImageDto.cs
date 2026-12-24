namespace PiranhaCommerce.Catalog;

/// <param name="Url">Where a shop front fetches the picture (anonymous, cacheable): add <c>?width=</c> for the smallest made size at least that big.</param>
public sealed record ProductImageDto(
    Guid Id, Guid ProductId, string Url, string? AltText, string? FileName, string ContentType, long SizeBytes, int? Width, int? Height, int Position, IReadOnlyList<int> Sizes);
