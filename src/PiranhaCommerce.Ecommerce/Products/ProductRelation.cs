using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A product the shop suggests alongside another. Kept per product and kind, in the order staff chose. One-way: making B related to A does not make A related to B.
/// The suggested product has no foreign key (the database would have two cascade paths to products); a suggestion whose product is gone is simply never shown.
/// </summary>
public class ProductRelation : Entity
{
    public Guid ProductId { get; set; }
    public Guid RelatedProductId { get; set; }
    public ProductRelationKind Kind { get; set; }
    public int SortOrder { get; set; }
}
