using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

public class ReturnRequestLine : Entity
{
    public Guid ReturnRequestId { get; set; }
    public Guid OrderLineId { get; set; }
    public int Quantity { get; set; }
}
