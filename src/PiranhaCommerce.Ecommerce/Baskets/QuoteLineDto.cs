namespace PiranhaCommerce.Ecommerce;

/// <summary>One basket line as it will be charged: the goods after its share of any discount, its tax, and the two added together, so a shop can show tax-inclusive line prices.</summary>
public sealed record QuoteLineDto(
    Guid ProductId, string Name, int Quantity, decimal UnitPrice, decimal LineTotal, decimal DiscountAmount, string? TaxName, decimal TaxRate, decimal TaxAmount, decimal LineTotalIncludingTax);
