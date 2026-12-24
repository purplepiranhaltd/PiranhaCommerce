using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class SpecAttributeInput
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = "";

    /// <summary>Lower case letters, digits and single hyphens, unique among attributes. Unlike a brand's, an attribute's slug is never empty: leave it out and it is made from the name (a name with no letters or digits needs one given).</summary>
    [StringLength(200)]
    public string? Slug { get; set; }

    [Range(0, 1_000_000)]
    public int DisplayOrder { get; set; }

    public bool Filterable { get; set; } = true;
}
