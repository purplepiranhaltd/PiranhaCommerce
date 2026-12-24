namespace PiranhaCommerce.Ecommerce;

/// <summary>One line of the tax summary: how much tax at which named rate.</summary>
public sealed record TaxLineDto(string Name, decimal Rate, decimal Amount);
