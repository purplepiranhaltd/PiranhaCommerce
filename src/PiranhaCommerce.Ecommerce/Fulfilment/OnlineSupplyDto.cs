namespace PiranhaCommerce.Ecommerce;

/// <param name="Locations">Every location that is active and holds stock; those that supply first, in order.</param>
/// <param name="LocationsAnswerReturnRequests">Staff at a location may answer return requests for the items it supplies.</param>
public sealed record OnlineSupplyDto(string Rule, IReadOnlyList<AllocationRuleDto> Rules, IReadOnlyList<SupplyLocationDto> Locations, bool LocationsAnswerReturnRequests = false);
