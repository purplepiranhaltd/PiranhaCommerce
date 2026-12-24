namespace PiranhaCommerce.Customers;

public sealed record RefreshResult(Guid CustomerId, string Email, int SessionVersion, string RefreshToken, Guid SessionId);
