namespace PiranhaCommerce.Ecommerce;

/// <param name="RegularPrice">The product's own price, shown when a customer group gives this shopper a lower <paramref name="UnitPrice"/>; null when they pay the regular price.</param>
public sealed record BasketLineDto(Guid ProductId, string Name, string? Sku, decimal UnitPrice, int Quantity, decimal LineTotal, bool Available, decimal? RegularPrice = null);
