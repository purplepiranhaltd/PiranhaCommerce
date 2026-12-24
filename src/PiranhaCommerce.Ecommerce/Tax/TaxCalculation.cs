namespace PiranhaCommerce.Ecommerce;

/// <param name="Lines">Tax per line, in the order the lines were given.</param>
public sealed record TaxCalculation(
    IReadOnlyList<TaxedAmount> Lines, TaxedAmount Shipping, decimal Tax, decimal Total, string? SummaryName, decimal SummaryRate,
    IReadOnlyList<TaxLineDto> Breakdown, decimal ShippingTotal, decimal Discount, IReadOnlyList<decimal> LineDiscounts);
