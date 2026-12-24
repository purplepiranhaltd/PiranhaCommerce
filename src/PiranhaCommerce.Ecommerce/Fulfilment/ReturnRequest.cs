using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A buyer's request to return goods they were sent. It moves no stock and no money: the return itself is recorded when the goods arrive
/// (and can name the request), and any refund is separate, as before. Open requests (Requested or Approved) hold back the quantity they
/// cover, so the same item cannot be asked for twice.
/// </summary>
public class ReturnRequest : Entity
{
    public Guid OrderId { get; set; }
    public ReturnRequestStatus Status { get; set; }
    /// <summary>A short reason, kept like a return's reason.</summary>
    public required string Reason { get; set; }
    /// <summary>The buyer's free text. Personal data: cleared when they are erased.</summary>
    public string? Note { get; set; }
    /// <summary>What staff told the buyer. Cleared on erasure too.</summary>
    public string? ResponseNote { get; set; }
    public DateTimeOffset RequestedUtc { get; set; }
    public DateTimeOffset? RespondedUtc { get; set; }
    public string? RespondedBy { get; set; }
    public Guid? ReceivedReturnId { get; set; }
    public List<ReturnRequestLine> Lines { get; set; } = [];
}
