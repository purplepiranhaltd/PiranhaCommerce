using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class StockTransferInput
{
    public Guid FromLocationId { get; set; }
    public Guid ToLocationId { get; set; }
    [StringLength(500)] public string? Note { get; set; }
    public List<StockTransferLineInput> Lines { get; set; } = [];
}
