using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class TwoFactorSetupTokenInput
{
    [Required, StringLength(200)] public string SetupToken { get; set; } = "";
}
