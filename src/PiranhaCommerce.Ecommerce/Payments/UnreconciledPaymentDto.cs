namespace PiranhaCommerce.Ecommerce;

public sealed record UnreconciledPaymentDto(
    Guid Id, string Provider, GatewayEventKind Kind, Guid OrderId, string? OrderReference, decimal Amount, string Currency, string Reference,
    string Reason, DateTimeOffset CreatedUtc, DateTimeOffset? ResolvedUtc, string? ResolvedBy, string? Resolution);
