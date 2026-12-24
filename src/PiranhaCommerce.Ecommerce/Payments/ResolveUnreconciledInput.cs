using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ResolveUnreconciledInput
{
    [Required, StringLength(500)] public string Resolution { get; set; } = "";
}
