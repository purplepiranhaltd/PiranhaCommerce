using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A country a shipping method is limited to. A method with no countries and no zones goes everywhere its provider prices.</summary>
[Audited]
public class ShippingMethodCountry
{
    public Guid MethodId { get; set; }
    /// <summary>Two letters, upper case.</summary>
    public required string CountryCode { get; set; }
}
