using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>How much of one order line was taken from one location, and how much of that has been sent.</summary>
public class OrderAllocation : Entity
{
    public Guid OrderId { get; set; }
    public Guid OrderLineId { get; set; }
    public Guid LocationId { get; set; }
    public int Quantity { get; set; }
    public int QuantityShipped { get; set; }
}
