namespace PiranhaCommerce.Ecommerce;

public sealed record PaymentSessionDto(string Provider, decimal Amount, string Currency, string? RedirectUrl, string? ProviderReference);
