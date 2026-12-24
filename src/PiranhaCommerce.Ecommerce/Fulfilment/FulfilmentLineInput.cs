using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class FulfilmentLineInput
{
    public Guid OrderLineId { get; set; }

    [Range(1, OrderLineQuantity.Max)]
    public int Quantity { get; set; }
}
