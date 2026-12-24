using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class CodeInput
{
    [Required, StringLength(64)] public string Code { get; set; } = "";
}
