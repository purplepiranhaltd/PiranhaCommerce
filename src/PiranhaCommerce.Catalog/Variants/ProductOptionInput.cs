using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class ProductOptionInput
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = "";

    /// <summary>The values to start with (more can be added later).</summary>
    public List<string> Values { get; set; } = [];
}
