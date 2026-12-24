using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class ProductOptionRenameInput
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = "";
}
