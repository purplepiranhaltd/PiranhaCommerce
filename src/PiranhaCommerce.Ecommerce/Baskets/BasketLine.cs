using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

public class BasketLine : Entity
{
    public Guid BasketId { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}
