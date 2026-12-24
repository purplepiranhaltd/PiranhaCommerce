using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A quantity break: buy at least <see cref="MinQuantity"/> and each costs <see cref="Price"/>, or <see cref="Percent"/> off the regular price.
/// Optionally only for the members of one customer group. Several can apply; the cheapest wins, and never dearer than any other price the buyer gets.
/// </summary>
[Audited]
public class ProductPriceBreak : Entity
{
    public Guid ProductId { get; set; }
    /// <summary>Null for everyone.</summary>
    public Guid? GroupId { get; set; }
    public int MinQuantity { get; set; }
    /// <summary>The unit price at this quantity. Exactly one of <see cref="Price"/> and <see cref="Percent"/> is set.</summary>
    public decimal? Price { get; set; }
    public decimal? Percent { get; set; }
}
