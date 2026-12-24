using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A buyer disputed a card payment with their bank (a chargeback). The provider reports it; the shop has until <see cref="RespondByUtc"/> to
/// answer in the provider's own dashboard. Winning moves no money here (the provider gives it back). Losing is booked as a refund on the order,
/// because the money has gone back to the buyer's card.
/// </summary>
public class PaymentDispute : Entity
{
    public required string Provider { get; set; }
    /// <summary>The provider's id for the dispute. Unique per provider, so a replayed webhook never records one twice.</summary>
    public required string Reference { get; set; }
    public Guid OrderId { get; set; }
    public decimal Amount { get; set; }
    public required string Currency { get; set; }
    public DisputeStatus Status { get; set; }
    /// <summary>The reason the bank gave, as the provider reports it (e.g. fraudulent, product_not_received).</summary>
    public string? Reason { get; set; }
    public DateTimeOffset OpenedUtc { get; set; }
    public DateTimeOffset? RespondByUtc { get; set; }
    public DateTimeOffset? ClosedUtc { get; set; }
    /// <summary>What the provider charged the shop for the dispute (a cost of doing business, not part of the order), when it said.</summary>
    public decimal? Fee { get; set; }
    /// <summary>When the shop's evidence was sent to the bank. Null until then; once set it cannot be changed.</summary>
    public DateTimeOffset? EvidenceSubmittedUtc { get; set; }
}
