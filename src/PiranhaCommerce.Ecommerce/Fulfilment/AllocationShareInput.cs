namespace PiranhaCommerce.Ecommerce;

public sealed class AllocationShareInput
{
    public Guid OrderLineId { get; set; }
    public Guid LocationId { get; set; }
    public int Quantity { get; set; }
}
