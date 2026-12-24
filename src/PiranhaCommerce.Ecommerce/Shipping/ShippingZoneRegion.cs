using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// One country, or a few of its postcode areas, in a zone. <see cref="Prefix"/> is empty for the whole country. A (country, prefix) pair belongs to one zone only,
/// so a destination is never in two. The country <c>*</c> is "everywhere not named in another zone".
/// </summary>
public class ShippingZoneRegion : Entity
{
    public Guid ZoneId { get; set; }
    public required string CountryCode { get; set; }

    /// <summary>Upper case, no spaces; empty for the whole country.</summary>
    public string Prefix { get; set; } = "";
}
