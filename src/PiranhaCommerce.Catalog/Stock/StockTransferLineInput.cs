namespace PiranhaCommerce.Catalog;

public sealed class StockTransferLineInput
{
    public Guid ProductId { get; set; }
    /// <summary>Up to 4 decimal places. When sending it must be above zero; when receiving, zero is allowed (nothing of it arrived).</summary>
    public decimal Quantity { get; set; }
}
