namespace PiranhaCommerce.Ecommerce;

/// <param name="LineAmounts">Each line after its share of the discounts.</param>
/// <param name="LineDiscounts">What the discounts took off each line.</param>
public sealed record PricedSale(IReadOnlyList<decimal> LineAmounts, decimal Shipping, IReadOnlyList<decimal> LineDiscounts);
