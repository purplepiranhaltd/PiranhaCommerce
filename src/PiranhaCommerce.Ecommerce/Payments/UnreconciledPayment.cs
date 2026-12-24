using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Money a gateway says moved that the core could not book against an order (the order was cancelled, the payment would over-pay it,
/// the currency differs, the order is unknown). The gateway has been answered, so it will not retry: this row is how a person finds out.
/// It stays open until someone resolves it, or a retry books it.
/// </summary>
public class UnreconciledPayment : Entity
{
    public required string Provider { get; set; }
    public GatewayEventKind Kind { get; set; }

    /// <summary>The order the gateway named. A plain value, not a link: it may not exist.</summary>
    public Guid OrderId { get; set; }
    public decimal Amount { get; set; }
    public required string Currency { get; set; }

    /// <summary>The gateway's id for the payment or refund. Unique per provider, so a replayed webhook never lists the same money twice.</summary>
    public required string Reference { get; set; }

    /// <summary>Why it could not be booked, as of the last attempt.</summary>
    public required string Reason { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? ResolvedUtc { get; set; }
    public string? ResolvedBy { get; set; }

    /// <summary>What was done about it ("refunded in the Stripe dashboard", "booked by retry").</summary>
    public string? Resolution { get; set; }
}
