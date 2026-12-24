namespace PiranhaCommerce.Ecommerce;

public sealed record PaymentDisputeDto(
    Guid Id, string Provider, string Reference, Guid OrderId, string OrderReference, decimal Amount, string Currency, DisputeStatus Status,
    string? Reason, DateTimeOffset OpenedUtc, DateTimeOffset? RespondByUtc, DateTimeOffset? ClosedUtc, decimal? Fee = null, DateTimeOffset? EvidenceSubmittedUtc = null);
