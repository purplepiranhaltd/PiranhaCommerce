using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Stored value a customer pays with. It is a way of PAYING, not a discount: it never changes the price or the tax, only how much of
/// the total is still owed. The code is worth money to whoever holds it, so only a hash of it is stored: the full code is shown once,
/// when the voucher is issued.
/// </summary>
[Audited]
public class GiftVoucher : AuditableEntity
{
    /// <summary>SHA-256 (hex) of the code with dashes and spaces removed, upper-case.</summary>
    public required string CodeHash { get; set; }

    /// <summary>The last four characters, so staff and customers can tell vouchers apart without the secret.</summary>
    public required string CodeLast4 { get; set; }

    public decimal InitialValue { get; set; }

    /// <summary>What is left. Always equals the sum of the voucher's ledger entries.</summary>
    public decimal Balance { get; set; }

    public required string Currency { get; set; }
    public DateTimeOffset? ExpiresUtc { get; set; }
    public bool Active { get; set; } = true;
    [AuditMask] public string? Note { get; set; }
}
