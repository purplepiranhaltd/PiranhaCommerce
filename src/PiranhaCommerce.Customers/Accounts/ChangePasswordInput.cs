using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class ChangePasswordInput
{
    [Required, StringLength(128)] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(128)] public string NewPassword { get; set; } = "";
}
