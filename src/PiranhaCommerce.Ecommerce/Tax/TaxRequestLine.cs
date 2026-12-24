namespace PiranhaCommerce.Ecommerce;

/// <param name="TaxClassId">The product's class, or the default class when it has none.</param>
/// <param name="Amount">The line after its share of any discount, before tax.</param>
public sealed record TaxRequestLine(Guid ProductId, int Quantity, Guid TaxClassId, decimal Amount);
