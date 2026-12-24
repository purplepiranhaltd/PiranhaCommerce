using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

/// <summary>One of the answers an attribute allows (the attribute "Finish" has "Matte").</summary>
[Audited]
public class SpecValue : AuditableEntity
{
    public Guid AttributeId { get; set; }
    public required string Value { get; set; }
    public required string NormalizedValue { get; set; }

    /// <summary>Unique within the attribute. Always set.</summary>
    public required string Slug { get; set; }

    public int DisplayOrder { get; set; }
}
