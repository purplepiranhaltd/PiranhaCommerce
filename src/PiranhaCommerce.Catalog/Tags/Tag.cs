using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

/// <summary>
/// A free-form label on products ("Summer", "Gift idea", "Bestseller"). Unlike a specification there is no fixed list: naming a tag on a product makes it when it is new.
/// A product can have many, and shoppers can browse by them.
/// </summary>
[Audited]
public class Tag : AuditableEntity
{
    public required string Name { get; set; }

    /// <summary>The name in upper case, trimmed: what makes names unique whatever their letter case.</summary>
    public required string NormalizedName { get; set; }

    /// <summary>What a shop front uses in an address. Always set and unique; made from the name unless one is given.</summary>
    public required string Slug { get; set; }
}
