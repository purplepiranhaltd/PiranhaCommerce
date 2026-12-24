using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Web.Shop;

/// <summary>A way of delivering this basket to the address given, with what the whole order would then cost.</summary>
public sealed record DeliveryChoice(ShippingOptionDto Option, QuoteDto Quote);
