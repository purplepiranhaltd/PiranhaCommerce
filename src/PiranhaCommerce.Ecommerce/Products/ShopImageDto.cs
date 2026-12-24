namespace PiranhaCommerce.Ecommerce;

public sealed record ShopImageDto(Guid Id, string Url, string? AltText, int? Width, int? Height);
