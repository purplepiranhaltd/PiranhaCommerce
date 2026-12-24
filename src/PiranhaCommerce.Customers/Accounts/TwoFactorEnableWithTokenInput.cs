using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class TwoFactorEnableWithTokenInput
{
    [Required, StringLength(200)] public string SetupToken { get; set; } = "";
    [Required, StringLength(32)] public string Code { get; set; } = "";
}
