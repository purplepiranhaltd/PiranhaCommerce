using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class VoucherAdjustInput
{
    /// <summary>Positive adds value, negative removes it. The balance cannot go below zero.</summary>
    [Range(-1_000_000, 1_000_000)] public decimal Amount { get; set; }
    [Required, StringLength(200)] public string Reason { get; set; } = "";
}
