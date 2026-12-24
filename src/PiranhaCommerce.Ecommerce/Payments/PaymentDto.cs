namespace PiranhaCommerce.Ecommerce;

public sealed record PaymentDto(
    Guid Id, Guid OrderId, PaymentKind Kind, string Provider, decimal Amount, string Currency, string? Reference, string? Note, string? Actor, DateTimeOffset CreatedUtc);
