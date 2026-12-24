using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A named part of the world a shipping method prices as one: some countries, or only some postcodes of a country (the Highlands and Islands, Northern Ireland,
/// the Channel Islands). A destination belongs to exactly one zone; shipping rates can be set per zone instead of per country.
/// </summary>
[Audited]
public class ShippingZone : AuditableEntity
{
    public required string Name { get; set; }
    public int Position { get; set; }
}
