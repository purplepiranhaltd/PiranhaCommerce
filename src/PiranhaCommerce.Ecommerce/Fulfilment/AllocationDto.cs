namespace PiranhaCommerce.Ecommerce;

/// <summary>How much of an order line was taken from a location, and how much of that has gone. For staff only.</summary>
/// <param name="CanFulfil">The person asking may send, and take back, what this location supplies.</param>
public sealed record AllocationDto(Guid OrderLineId, string Name, string? Sku, Guid LocationId, string LocationCode, string LocationName, int Quantity, int QuantityShipped, bool CanFulfil = true);
