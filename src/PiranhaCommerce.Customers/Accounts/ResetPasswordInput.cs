using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class ResetPasswordInput
{
    [Required, StringLength(256)] public string Email { get; set; } = "";
    [Required, StringLength(200)] public string Token { get; set; } = "";
    [Required, StringLength(128)] public string NewPassword { get; set; } = "";
}
