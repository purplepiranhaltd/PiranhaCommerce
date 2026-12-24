using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A shipping zone a shipping method is limited to (with <see cref="ShippingMethodCountry"/>: the method goes to any of them).</summary>
[Audited]
public class ShippingMethodZone
{
    public Guid MethodId { get; set; }
    public Guid ZoneId { get; set; }
}
