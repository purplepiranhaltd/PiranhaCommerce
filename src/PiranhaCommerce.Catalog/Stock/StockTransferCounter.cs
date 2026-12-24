namespace PiranhaCommerce.Catalog;

/// <summary>Single-row counter behind transfer numbers, taken inside the send transaction.</summary>
public class StockTransferCounter
{
    public int Id { get; set; } = 1;
    public long LastNumber { get; set; }
}
