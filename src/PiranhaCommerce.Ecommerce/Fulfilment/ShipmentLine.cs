using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

public class ShipmentLine : Entity
{
    public Guid ShipmentId { get; set; }
    public Guid OrderLineId { get; set; }
    public int Quantity { get; set; }
}
