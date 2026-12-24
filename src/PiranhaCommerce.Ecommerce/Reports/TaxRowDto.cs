namespace PiranhaCommerce.Ecommerce;

/// <param name="Shipping">True for the tax charged on delivery.</param>
/// <param name="Taxable">What the tax was charged on.</param>
public sealed record TaxRowDto(string Name, decimal Rate, bool Shipping, decimal Taxable, decimal Tax);
