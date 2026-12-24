namespace PiranhaCommerce.Ecommerce;

/// <summary>What a buyer may see of a shipment: no member of staff.</summary>
public sealed record ShipmentSummaryDto(Guid Id, DateTimeOffset ShippedUtc, string? Carrier, string? TrackingNumber, string? TrackingUrl, IReadOnlyList<ShipmentLineDto> Lines);
