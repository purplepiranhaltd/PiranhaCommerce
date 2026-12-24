namespace PiranhaCommerce.Ecommerce;

/// <summary>Where one line's unsent items could be taken from. <paramref name="Held"/> is what the order has set aside there now, <paramref name="Free"/> what else is on the shelf.</summary>
public sealed record AllocationChoiceDto(Guid LocationId, string LocationName, int Held, int Free);
