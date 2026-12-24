using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ReturnRequestLineInput
{
    public Guid OrderLineId { get; set; }
    [Range(1, OrderLineQuantity.Max)] public int Quantity { get; set; }
}
