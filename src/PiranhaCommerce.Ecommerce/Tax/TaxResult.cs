namespace PiranhaCommerce.Ecommerce;

/// <param name="Lines">Tax per line, in the order of <see cref="TaxRequest.Lines"/>.</param>
public sealed record TaxResult(IReadOnlyList<TaxedAmount> Lines, TaxedAmount Shipping);
