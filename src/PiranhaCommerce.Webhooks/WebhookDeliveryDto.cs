namespace PiranhaCommerce.Webhooks;

public sealed record WebhookDeliveryDto(
    Guid Id, Guid EventId, Guid EndpointId, string EventType, WebhookDeliveryStatus Status, int Attempts, DateTimeOffset NextAttemptUtc,
    int? LastStatusCode, string? LastError, string? LastResponse, DateTimeOffset CreatedUtc, DateTimeOffset? CompletedUtc, bool IsTest);
