using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A category in a sale: covers its products and those of its sub-categories.</summary>
[Audited]
public class SaleCategory
{
    public Guid SaleId { get; set; }
    public Guid CategoryId { get; set; }
}
