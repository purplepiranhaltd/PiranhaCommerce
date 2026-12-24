using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class TwoFactorCodeInput
{
    [Required, StringLength(32)] public string Code { get; set; } = "";
}
