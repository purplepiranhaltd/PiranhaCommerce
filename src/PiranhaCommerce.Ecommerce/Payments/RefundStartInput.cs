using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class RefundStartInput
{
    [Range(0.01, 1_000_000_000)]
    public decimal Amount { get; set; }

    /// <summary>Send the same value again to repeat a request safely (a double click, a retry). A new value is a new refund.</summary>
    [StringLength(100)]
    public string? IdempotencyKey { get; set; }
}
