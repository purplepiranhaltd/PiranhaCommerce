using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

/// <summary>
/// A place in the business: a shop, a warehouse, a back room, or a grouping such as a region. Locations form one tree whose root is the
/// default location, which always exists.
/// </summary>
[Audited]
public class StockLocation : Entity
{
    /// <summary>Short stable identifier for integrations. Stored upper-case; unique; cannot be changed after creation.</summary>
    public required string Code { get; set; }
    public required string Name { get; set; }
    public bool Active { get; set; } = true;

    /// <summary>The location this one is inside. Null for the root, and also for a location directly under it that was made before the tree.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>False for a place that only groups others (a region, or a head office with no shelves).</summary>
    public bool HoldsStock { get; set; } = true;

    /// <summary>Where it is, as a UK postcode in the usual form (upper case, one space). Used to find the location nearest a buyer. Null when not given.</summary>
    public string? Postcode { get; set; }
}
