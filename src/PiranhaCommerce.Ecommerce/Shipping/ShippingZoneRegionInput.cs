using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ShippingZoneRegionInput
{
    [Required, RegularExpression(@"^(\*|[A-Za-z]{2})$", ErrorMessage = "Use a two-letter country code such as GB, or * for everywhere else.")]
    public string CountryCode { get; set; } = "";

    /// <summary>
    /// Postcode starts, such as <c>BT</c>, <c>IV</c> or <c>HS</c>. Empty means the whole country. A start made of letters only matches a postcode where a digit
    /// follows it, so <c>B</c> means Birmingham (B1, B23) and not BA, BB or BT; write <c>BT</c> for Belfast.
    /// </summary>
    [MaxLength(200)] public List<string> PostcodePrefixes { get; set; } = [];
}
