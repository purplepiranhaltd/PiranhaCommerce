namespace PiranhaCommerce.Ecommerce;

/// <param name="Reference">The gateway's id for the refund: the same one its webhook will carry, which is what stops the refund being booked twice.</param>
/// <param name="Succeeded">False while the gateway is still working on it (some methods take days); the webhook books it when it finishes.</param>
public sealed record GatewayRefund(string Reference, string Status, bool Succeeded, decimal Amount, string Currency);
