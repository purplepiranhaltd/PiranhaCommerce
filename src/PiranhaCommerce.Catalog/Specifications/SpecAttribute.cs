using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

/// <summary>A fact about products that has a fixed list of answers, such as Finish (Matte, Satin, Glossy) or Skin type. Shown on the product page, and optionally offered to shoppers as a filter.</summary>
[Audited]
public class SpecAttribute : AuditableEntity
{
    public required string Name { get; set; }

    /// <summary>The name in upper case, trimmed: what makes names unique whatever their letter case.</summary>
    public required string NormalizedName { get; set; }

    /// <summary>What a shop front uses to name this attribute in an address. Always set and unique.</summary>
    public required string Slug { get; set; }

    public int DisplayOrder { get; set; }

    /// <summary>Whether shoppers can filter a listing by this attribute.</summary>
    public bool Filterable { get; set; } = true;
}
