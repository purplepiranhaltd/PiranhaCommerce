namespace PiranhaCommerce.Ecommerce;

/// <param name="LocationIds">The locations that supply online orders, most preferred first.</param>
/// <param name="Rule">The key of the rule to use; unchanged when left out.</param>
/// <param name="LocationsAnswerReturnRequests">Whether staff at a location may answer return requests for its items; unchanged when left out.</param>
public sealed record OnlineSupplyInput(IReadOnlyList<Guid> LocationIds, string? Rule = null, bool? LocationsAnswerReturnRequests = null);
