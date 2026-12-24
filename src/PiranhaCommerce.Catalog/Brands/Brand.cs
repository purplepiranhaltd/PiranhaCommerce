using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

/// <summary>A maker or label whose products are sold (shared by every sales channel). A product has at most one.</summary>
[Audited]
public class Brand : AuditableEntity
{
    public required string Name { get; set; }

    /// <summary>The name in upper case, trimmed: what makes names unique whatever their letter case.</summary>
    public required string NormalizedName { get; set; }

    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool Active { get; set; } = true;

    /// <summary>The address segment a shop front uses for this brand (lower case letters, digits and single hyphens). Unique. Empty means none.</summary>
    public string? Slug { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
}
