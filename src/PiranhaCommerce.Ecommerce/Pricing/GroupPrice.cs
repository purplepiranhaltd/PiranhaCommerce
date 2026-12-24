using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A fixed price for one product for the members of one customer group. It beats the group's percentage for that product.</summary>
[Audited]
public class GroupPrice
{
    public Guid GroupId { get; set; }
    public Guid ProductId { get; set; }
    public decimal Price { get; set; }
}
