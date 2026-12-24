using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class TagInput
{
    [Required, StringLength(50, MinimumLength = 1)]
    public string Name { get; set; } = "";

    /// <summary>Lower case letters, digits and single hyphens, unique among tags. Left out, it is made from the name (a name with no letters or digits needs one given).</summary>
    [StringLength(200)]
    public string? Slug { get; set; }
}
