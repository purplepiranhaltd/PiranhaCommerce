using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Catalog;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Online-store data for a catalogue <see cref="Product"/> (one row per product that has been configured).
/// A product with no row is not listed online. EPOS would keep its own equivalent table.
/// </summary>
[Audited]
public class ProductListing
{
    public Guid ProductId { get; set; }
    public bool Published { get; set; }

    /// <summary>The product's tax class. Null means the store's default class.</summary>
    public Guid? TaxClassId { get; set; }

    /// <summary>The product's weight in grams, for shipping rates by weight. Null counts as nothing.</summary>
    public int? WeightGrams { get; set; }

    /// <summary>The fewest that can be ordered at once (a line of fewer is refused). Null for no minimum.</summary>
    public int? MinOrderQuantity { get; set; }

    /// <summary>The most that can be ordered at once. Null for no maximum.</summary>
    public int? MaxOrderQuantity { get; set; }
}
