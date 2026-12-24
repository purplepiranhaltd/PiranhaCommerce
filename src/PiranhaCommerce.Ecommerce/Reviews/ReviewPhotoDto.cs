namespace PiranhaCommerce.Ecommerce;

/// <param name="Url">Where a shop front fetches it (anonymous, cacheable; add <c>?width=</c> for the smallest made size at least that big). It answers 404 until the review is approved: the writer and staff have their own addresses.</param>
public sealed record ReviewPhotoDto(Guid Id, string Url, int? Width, int? Height);
