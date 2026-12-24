using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

/// <summary>
/// An option a product comes in (Size, Colour). A product with options is the "parent": it holds the shared name, description and categories and is
/// never bought itself. Each combination of values is a variant, which is an ordinary <see cref="Product"/> (own SKU, price, stock, barcodes, listing),
/// so stock, baskets, orders, sales and group prices all work on variants with no special cases.
/// </summary>
[Audited]
public class ProductOption : Entity
{
    public Guid ProductId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }
}
