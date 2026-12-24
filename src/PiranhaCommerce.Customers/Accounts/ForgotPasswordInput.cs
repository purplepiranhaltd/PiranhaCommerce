using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class ForgotPasswordInput
{
    [Required, StringLength(256)] public string Email { get; set; } = "";
}
