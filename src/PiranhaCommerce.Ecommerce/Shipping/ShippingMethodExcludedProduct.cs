using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A product that stops a shipping method being offered when it is in the basket (a sofa that cannot go by post, say).</summary>
[Audited]
public class ShippingMethodExcludedProduct
{
    public Guid MethodId { get; set; }
    public Guid ProductId { get; set; }
}
