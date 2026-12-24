using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Money received for, or returned against, an order. Append-only like the stock ledger: a mistake is corrected with a refund, never
/// by editing or deleting a row. Amounts are always positive; <see cref="Kind"/> says which way the money went.
/// </summary>
public class Payment : Entity
{
    public Guid OrderId { get; set; }
    public PaymentKind Kind { get; set; }
    public required string Provider { get; set; }
    public decimal Amount { get; set; }
    public required string Currency { get; set; }
    /// <summary>The provider's own id (a card receipt, a bank reference). Unique per provider, which makes retries safe.</summary>
    public string? Reference { get; set; }
    public string? Note { get; set; }
    public string? Actor { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
