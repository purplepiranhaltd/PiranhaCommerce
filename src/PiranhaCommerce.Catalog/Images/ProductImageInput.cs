using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class ProductImageInput
{
    [StringLength(200)]
    public string? AltText { get; set; }
}
