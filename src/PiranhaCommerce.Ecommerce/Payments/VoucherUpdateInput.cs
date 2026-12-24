using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class VoucherUpdateInput
{
    public bool Active { get; set; } = true;
    public DateTimeOffset? ExpiresUtc { get; set; }
    [StringLength(200)] public string? Note { get; set; }
}
