using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A category (with its sub-categories) whose products stop a shipping method being offered when one is in the basket.</summary>
[Audited]
public class ShippingMethodExcludedCategory
{
    public Guid MethodId { get; set; }
    public Guid CategoryId { get; set; }
}
