namespace PiranhaCommerce.Ecommerce;

public sealed record ShipmentLineDto(Guid OrderLineId, string Name, string? Sku, int Quantity);
