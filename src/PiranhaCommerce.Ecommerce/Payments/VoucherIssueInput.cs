using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class VoucherIssueInput
{
    [Range(0.01, 1_000_000)] public decimal Value { get; set; }
    public DateTimeOffset? ExpiresUtc { get; set; }
    [StringLength(200)] public string? Note { get; set; }
}
