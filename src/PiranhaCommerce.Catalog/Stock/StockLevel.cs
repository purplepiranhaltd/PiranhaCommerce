namespace PiranhaCommerce.Catalog;

/// <summary>Quantity on hand for a product at one location. Only ever changed together with a <see cref="StockMovement"/>.</summary>
public class StockLevel
{
    public Guid ProductId { get; set; }
    public Guid LocationId { get; set; }

    /// <summary>decimal(18,4): fractional quantities allow weighed goods (EPOS). Can go negative only when a caller allows it.</summary>
    public decimal Quantity { get; set; }
}
