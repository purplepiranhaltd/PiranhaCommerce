namespace PiranhaCommerce.Ecommerce;

public sealed record AllocationChoiceLineDto(Guid OrderLineId, string Name, string? Sku, int ToSend, IReadOnlyList<AllocationChoiceDto> Locations);
