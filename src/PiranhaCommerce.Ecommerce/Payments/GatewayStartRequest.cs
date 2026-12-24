namespace PiranhaCommerce.Ecommerce;

/// <param name="Amount">What is still owed on the order, in <paramref name="Currency"/>.</param>
public sealed record GatewayStartRequest(Guid OrderId, string OrderReference, decimal Amount, string Currency, string? CustomerEmail);
