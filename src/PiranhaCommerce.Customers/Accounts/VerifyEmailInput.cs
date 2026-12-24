using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class VerifyEmailInput
{
    [Required, StringLength(256)] public string Email { get; set; } = "";
    [Required, StringLength(200)] public string Token { get; set; } = ""; // Unsigned codes are single use and expire
}
