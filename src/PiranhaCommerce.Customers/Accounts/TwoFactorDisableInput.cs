using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class TwoFactorDisableInput
{
    [Required, StringLength(128)] public string Password { get; set; } = "";
    [Required, StringLength(32)] public string Code { get; set; } = "";
}
