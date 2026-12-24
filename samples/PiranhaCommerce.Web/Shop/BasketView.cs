using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Web.Shop;

/// <summary>The basket as the shopper sees it: the lines and what they will cost (tax and any code included), before delivery is chosen.</summary>
public sealed record BasketView(BasketDto Basket, QuoteDto? Quote, IReadOnlyList<BasketLineView> Lines);
