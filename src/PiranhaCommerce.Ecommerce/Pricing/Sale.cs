using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A sale: between two dates, a percentage off some or all products, or a fixed sale price on named ones. Everyone gets the sale price, signed in or not.
/// </summary>
[Audited]
public class Sale : AuditableEntity
{
    public required string Name { get; set; }
    public DateTimeOffset StartsUtc { get; set; }
    public DateTimeOffset EndsUtc { get; set; }
    /// <summary>A switch to pull a sale early (or hold one back) without deleting it.</summary>
    public bool Enabled { get; set; } = true;
    /// <summary>Off the regular price of every product the sale covers that has no fixed sale price. 0 means only fixed sale prices apply.</summary>
    public decimal Percent { get; set; }
    /// <summary>Covers every product.</summary>
    public bool AllProducts { get; set; }
}
