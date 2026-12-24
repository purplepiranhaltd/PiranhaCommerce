namespace PiranhaCommerce.Catalog;

public sealed class StockTransferReceiveInput
{
    /// <summary>What actually arrived, by product. Lines left out count as received in full. Omit to receive everything as sent.</summary>
    public List<StockTransferLineInput>? Lines { get; set; }
}
