using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Catalog;

/// <summary>Marks a product as a variant of a parent. The primary key is the variant product itself.</summary>
[Audited]
public class ProductVariant
{
    public Guid ProductId { get; set; }
    public Guid ParentProductId { get; set; }
}
