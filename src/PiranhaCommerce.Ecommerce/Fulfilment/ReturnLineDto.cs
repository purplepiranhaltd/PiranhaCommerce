namespace PiranhaCommerce.Ecommerce;

public sealed record ReturnLineDto(Guid OrderLineId, string Name, string? Sku, int Quantity, bool Restocked);
