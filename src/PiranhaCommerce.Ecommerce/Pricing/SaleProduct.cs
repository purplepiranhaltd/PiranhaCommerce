using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A product named in a sale, with a fixed sale price or none (then the sale's percentage applies to it).</summary>
[Audited]
public class SaleProduct
{
    public Guid SaleId { get; set; }
    public Guid ProductId { get; set; }
    public decimal? Price { get; set; }
}
