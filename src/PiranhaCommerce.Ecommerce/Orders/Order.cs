using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A purchase. Everything on it is a copy taken at checkout (names, prices, addresses, email), so later edits to products or
/// customers - or erasing a customer - never change what was sold. <see cref="CustomerId"/> is a plain reference, not a foreign key.
/// </summary>
[Audited]
public class Order : AuditableEntity
{
    public long Number { get; set; }
    public OrderStage Stage { get; set; }
    public Guid? CustomerId { get; set; }
    [AuditMask] public required string Email { get; set; }
    public required string Currency { get; set; }
    public decimal Subtotal { get; set; }
    /// <summary>Copies of the chosen method's name and the price charged; later edits to the method never change the order.</summary>
    public string? ShippingMethodName { get; set; }
    public decimal ShippingTotal { get; set; }
    /// <summary>The promo code used and what it took off the goods (copies; the code is also kept as an id for giving the use back on cancel).</summary>
    public Guid? PromotionId { get; set; }
    public string? PromotionCode { get; set; }
    public decimal DiscountTotal { get; set; }
    /// <summary>The discount rules applied (copies), besides the promo code.</summary>
    public List<OrderDiscount> Discounts { get; set; } = [];
    /// <summary>The gift voucher paid with, and how much of the total it paid (also recorded as a payment). Given back if the order is cancelled.</summary>
    public Guid? VoucherId { get; set; }
    public decimal VoucherPaid { get; set; }
    /// <summary>Summary of the tax: the rate name when every taxed line shares one, "Tax" when mixed. Each line carries its own.</summary>
    public string? TaxName { get; set; }
    public decimal TaxRate { get; set; }
    /// <summary>All tax: the lines' tax plus <see cref="ShippingTax"/>.</summary>
    public decimal TaxTotal { get; set; }
    public decimal ShippingTax { get; set; }
    public string? ShippingTaxName { get; set; }
    public decimal ShippingTaxRate { get; set; }
    public decimal Total { get; set; }
    [AuditMask] public string? Notes { get; set; }
    /// <summary>Set when the buyer's personal data was erased. The order itself is kept for the shop's accounts; its email is an undeliverable placeholder.</summary>
    public DateTimeOffset? ErasedUtc { get; set; }
    public OrderAddress? ShippingAddress { get; set; }
    public OrderAddress? BillingAddress { get; set; }
    /// <summary>Staff have yet to confirm where it is sent from. Nothing can be sent until they have.</summary>
    public bool AwaitingAllocation { get; set; }
    public List<OrderLine> Lines { get; set; } = [];
}
