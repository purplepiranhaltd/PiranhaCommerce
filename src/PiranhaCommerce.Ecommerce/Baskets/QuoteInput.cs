using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class QuoteInput
{
    public Guid? ShippingMethodId { get; set; }
    [Required, RegularExpression("^[A-Za-z]{2}$")] public string CountryCode { get; set; } = "";

    /// <summary>The delivery postcode, when known: it decides the zone for a method priced by zone (the Highlands, say). Without it the country as a whole is used.</summary>
    [StringLength(20)] public string? PostalCode { get; set; }
}
