namespace PiranhaCommerce.Catalog;

public class StockTransferLine
{
    public Guid TransferId { get; set; }
    public Guid ProductId { get; set; }
    /// <summary>Copies, so the transfer still reads the same if the product is renamed.</summary>
    public required string ProductName { get; set; }
    public string? Sku { get; set; }
    public decimal QuantitySent { get; set; }
    /// <summary>Null until the transfer is received.</summary>
    public decimal? QuantityReceived { get; set; }
}
