using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class SpecValueInput
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Value { get; set; } = "";

    /// <summary>Unique within the attribute. Left out, it is made from the value.</summary>
    [StringLength(200)]
    public string? Slug { get; set; }

    [Range(0, 1_000_000)]
    public int DisplayOrder { get; set; }
}
