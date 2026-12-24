namespace PiranhaCommerce.Ecommerce;

/// <param name="RedirectUrl">Where to send the shopper to pay (a hosted page), or null for a gateway that needs no redirect.</param>
/// <param name="ProviderReference">The gateway's id for this attempt, for support. Not the payment reference: that comes with the confirmation.</param>
public sealed record GatewaySession(string? RedirectUrl, string? ProviderReference);
