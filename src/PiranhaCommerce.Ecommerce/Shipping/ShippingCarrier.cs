using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A courier: its name and how to build a link that tracks a parcel with it.</summary>
[Audited]
public class ShippingCarrier : AuditableEntity
{
    public required string Name { get; set; }

    /// <summary>A web address with <c>{tracking}</c> where the tracking number goes. Empty when the carrier has no public tracking page.</summary>
    public string? TrackingUrlTemplate { get; set; }
    public bool Active { get; set; } = true;
}
