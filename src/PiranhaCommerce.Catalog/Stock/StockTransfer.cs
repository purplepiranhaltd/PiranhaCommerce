using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

/// <summary>
/// Stock moved from one location to another by two people: one sends it (and the stock leaves the sending level at once), another receives it
/// (and it joins the receiving level). Between the two it is "in transit": counted on neither shelf, but listed here so it is never lost.
/// </summary>
[Audited]
public class StockTransfer : Entity
{
    public long Number { get; set; }
    public Guid FromLocationId { get; set; }
    public Guid ToLocationId { get; set; }
    public StockTransferStatus Status { get; set; }
    public string? Note { get; set; }

    public DateTimeOffset SentUtc { get; set; }
    public string? SentBy { get; set; }
    public Guid? SentByUserId { get; set; }

    public DateTimeOffset? ReceivedUtc { get; set; }
    public string? ReceivedBy { get; set; }
    public Guid? ReceivedByUserId { get; set; }

    public DateTimeOffset? CancelledUtc { get; set; }
    public string? CancelledBy { get; set; }

    /// <summary>True when what was received differs from what was sent on any line (damage, a miscount). Set when it is received.</summary>
    public bool HasDiscrepancy { get; set; }

    public List<StockTransferLine> Lines { get; set; } = [];
}
