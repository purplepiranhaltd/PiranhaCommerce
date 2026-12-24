namespace PiranhaCommerce.Ecommerce;

public sealed record ShipmentDto(
    Guid Id, Guid OrderId, DateTimeOffset ShippedUtc, string? Carrier, string? TrackingNumber, string? TrackingUrl, string? Actor, IReadOnlyList<ShipmentLineDto> Lines,
    Guid? LocationId = null);
