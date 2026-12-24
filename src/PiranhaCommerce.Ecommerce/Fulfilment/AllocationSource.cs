namespace PiranhaCommerce.Ecommerce;

/// <summary>A supplying location and what it has of each product being ordered.</summary>
/// <param name="Postcode">Where the location is, when it has said.</param>
public sealed record AllocationSource(Guid LocationId, IReadOnlyDictionary<Guid, int> Available, string? Postcode = null);
