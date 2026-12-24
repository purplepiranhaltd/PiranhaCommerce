using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

public class OrderReturnLine : Entity
{
    public Guid OrderReturnId { get; set; }
    public Guid OrderLineId { get; set; }
    public int Quantity { get; set; }
    public bool Restocked { get; set; }
}
