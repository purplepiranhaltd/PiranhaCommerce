using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class PaymentInput
{
    [Range(0.01, 1_000_000_000)]
    public decimal Amount { get; set; }

    /// <summary>Name of a registered <see cref="IPaymentProvider"/>; "manual" when omitted.</summary>
    [StringLength(50)]
    public string? Provider { get; set; }

    [StringLength(200)] public string? Reference { get; set; }
    [StringLength(500)] public string? Note { get; set; }

    /// <summary>Set by the host, never by a caller (an internal member is not read from a request): do not email the buyer about this refund.</summary>
    internal bool SuppressBuyerEmail { get; set; }
}
