using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class BrandInput
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = "";

    [StringLength(4000)]
    public string? Description { get; set; }

    [Range(0, 1_000_000)]
    public int DisplayOrder { get; set; }

    /// <summary>An inactive brand is hidden from shoppers, products and all; staff still see it.</summary>
    public bool Active { get; set; } = true;

    /// <summary>Lower case letters, digits and single hyphens, unique among brands (it is lower-cased for you). A PUT replaces it: leave it out to clear it.</summary>
    [StringLength(200)]
    public string? Slug { get; set; }

    [StringLength(200)]
    public string? MetaTitle { get; set; }

    [StringLength(500)]
    public string? MetaDescription { get; set; }
}
