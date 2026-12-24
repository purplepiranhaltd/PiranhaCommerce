namespace PiranhaCommerce.Ecommerce;

public sealed class RefundToVoucherInput
{
    [System.ComponentModel.DataAnnotations.Range(0.01, 1_000_000_000)] public decimal Amount { get; set; }
    [System.ComponentModel.DataAnnotations.StringLength(500)] public string? Note { get; set; }
}
