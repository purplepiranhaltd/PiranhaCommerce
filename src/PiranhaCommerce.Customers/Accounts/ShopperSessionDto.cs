namespace PiranhaCommerce.Customers;

/// <summary>One signed-in device of a shopper: its refresh chain. Id is what ends it.</summary>
public sealed record ShopperSessionDto(Guid Id, string Device, bool Current, DateTimeOffset StartedUtc, DateTimeOffset LastUsedUtc, DateTimeOffset ExpiresUtc);
