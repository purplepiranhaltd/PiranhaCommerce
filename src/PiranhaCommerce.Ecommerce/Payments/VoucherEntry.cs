using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Append-only ledger: every change to a voucher's balance is one row (positive adds, negative spends).</summary>
public class VoucherEntry : Entity
{
    public Guid VoucherId { get; set; }
    public decimal Amount { get; set; }
    public required string Kind { get; set; }
    public Guid? OrderId { get; set; }
    public string? Reference { get; set; }
    public string? Actor { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
