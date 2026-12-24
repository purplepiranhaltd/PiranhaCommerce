namespace PiranhaCommerce.Ecommerce;

/// <param name="Rank">Position among those that supply (1 first); null when it does not.</param>
/// <param name="Postcode">Where the location is, when it has said.</param>
/// <param name="PostcodeFound">Only when the nearest rule is chosen and the location has a postcode: whether the postcode service knows it. Null when not checked.</param>
public sealed record SupplyLocationDto(Guid LocationId, string Code, string Name, int? Rank, string? Postcode = null, bool? PostcodeFound = null);
