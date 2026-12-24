namespace PiranhaCommerce.Ecommerce;

public sealed record ReturnRequestLineDto(Guid OrderLineId, string Name, string? Sku, int Quantity);
