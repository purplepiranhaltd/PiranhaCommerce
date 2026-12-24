namespace PiranhaCommerce.Ecommerce;

/// <param name="RateCount">How many things use the zone: shipping rates (from every provider) and shipping methods limited to it. A zone in use cannot be deleted.</param>
public sealed record ShippingZoneDto(Guid Id, string Name, int Position, IReadOnlyList<ShippingZoneRegionDto> Regions, int RateCount = 0);
