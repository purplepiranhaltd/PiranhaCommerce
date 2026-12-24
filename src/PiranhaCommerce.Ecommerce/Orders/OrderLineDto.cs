namespace PiranhaCommerce.Ecommerce;

public sealed record OrderLineDto(
    Guid ProductId, string Name, string? Sku, decimal UnitPrice, int Quantity, decimal LineTotal, string? TaxName = null, decimal TaxRate = 0m, decimal TaxAmount = 0m, decimal DiscountAmount = 0m,
    Guid Id = default, int QuantityShipped = 0, int QuantityReturned = 0)
{
    /// <summary>What the customer paid for this line with its tax: the line total less its share of any discount, plus its tax.</summary>
    public decimal LineTotalIncludingTax => LineTotal - DiscountAmount + TaxAmount;
}
