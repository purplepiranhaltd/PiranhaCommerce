namespace PiranhaCommerce.Ecommerce;

public sealed record ShippingCarrierDto(Guid Id, string Name, string? TrackingUrlTemplate, bool Active);
