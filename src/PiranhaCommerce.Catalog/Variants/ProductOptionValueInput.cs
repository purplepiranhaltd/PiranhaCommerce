using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class ProductOptionValueInput
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Value { get; set; } = "";
}
