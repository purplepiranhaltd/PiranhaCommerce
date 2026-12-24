using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ShippingZoneInput
{
    [Required, StringLength(100, MinimumLength = 1)] public string Name { get; set; } = "";
    [Range(0, 10_000)] public int Position { get; set; }
    [MaxLength(300)] public List<ShippingZoneRegionInput> Regions { get; set; } = [];
}
