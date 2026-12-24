namespace PiranhaCommerce.Ecommerce;

/// <param name="Goods">Goods before any discount and before tax.</param>
/// <param name="Refunded">Money refunded in the period (by the date it was refunded) on orders that were not cancelled.</param>
/// <param name="Net">Total less Refunded.</param>
public sealed record SalesBucketDto(DateOnly Period, int Orders, int Units, decimal Goods, decimal Discounts, decimal Shipping, decimal Tax, decimal Total, decimal Refunded, decimal Net);
