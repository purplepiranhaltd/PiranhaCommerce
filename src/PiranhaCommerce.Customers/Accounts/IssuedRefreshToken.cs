namespace PiranhaCommerce.Customers;

/// <summary>A new refresh token and the device it belongs to.</summary>
public sealed record IssuedRefreshToken(string Token, Guid SessionId);
