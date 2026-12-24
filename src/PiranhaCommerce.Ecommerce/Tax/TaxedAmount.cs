namespace PiranhaCommerce.Ecommerce;

/// <param name="Name">What the tax is called on the order ("VAT"). Null when nothing is charged and there is no rate to show.</param>
/// <param name="Rate">Percent, e.g. 20 for 20%.</param>
public sealed record TaxedAmount(decimal Amount, string? Name, decimal Rate);
