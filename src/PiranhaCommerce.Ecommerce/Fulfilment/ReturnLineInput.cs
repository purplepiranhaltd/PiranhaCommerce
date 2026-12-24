using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ReturnLineInput
{
    public Guid OrderLineId { get; set; }

    [Range(1, OrderLineQuantity.Max)]
    public int Quantity { get; set; }

    /// <summary>Put the goods back on the shelf (default). Untick for damaged or unsellable goods.</summary>
    public bool Restock { get; set; } = true;
}
