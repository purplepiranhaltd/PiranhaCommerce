using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Web.Shop;

/// <summary>
/// What the shop's pages ask for, one call at a time. A server-rendered page and its layout load their data at the same moment, and both
/// would use the request's single database connection; this runs the calls in turn, and remembers the category tree for the request.
/// </summary>
public sealed record BasketLineView(BasketLineDto Line, QuoteLineDto? Priced, string? Slug, ShopImageDto? Image, string? Variant);
