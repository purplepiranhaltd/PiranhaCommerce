using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>What an order was given, copied when it was placed. Kept when the rule is later changed or deleted.</summary>
public class OrderDiscount : Entity
{
    public Guid OrderId { get; set; }
    public Guid? RuleId { get; set; }
    public required string Name { get; set; }
    public string? Code { get; set; }
    public decimal Amount { get; set; }
    public bool FreeShipping { get; set; }
}
