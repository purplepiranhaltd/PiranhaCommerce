using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

public class OrderLine : Entity
{
    public Guid OrderId { get; set; }
    public int Position { get; set; }
    /// <summary>The product at the time of sale. Deliberately restricted: a product that has been sold cannot be deleted.</summary>
    public Guid ProductId { get; set; }
    public required string Name { get; set; }
    public string? Sku { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
    /// <summary>This line's share of the order discount. Tax was charged on LineTotal minus this.</summary>
    public decimal DiscountAmount { get; set; }
    /// <summary>Copy of the rate that applied to this line when it was sold (null when untaxed).</summary>
    public string? TaxName { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TaxAmount { get; set; }
    /// <summary>How many have been sent, and how many of those came back. Counters that guard the records (shipments, returns) so that
    /// simultaneous staff cannot send or return more than exists; the shipment and return rows are the history.</summary>
    public int QuantityShipped { get; set; }
    public int QuantityReturned { get; set; }
}
