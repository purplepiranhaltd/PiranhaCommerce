namespace PiranhaCommerce.Ecommerce;

public sealed record ShippingZoneRegionDto(string CountryCode, IReadOnlyList<string> PostcodePrefixes);
