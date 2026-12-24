using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Webhooks;

/// <summary>One event going to one endpoint, with how many times it was tried and what came back.</summary>
public class WebhookDelivery : Entity
{
    public Guid EventId { get; set; }
    public Guid EndpointId { get; set; }
    public required string EventType { get; set; }
    public WebhookDeliveryStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptUtc { get; set; }

    /// <summary>While a sender is working on it, so another host does not send it too.</summary>
    public DateTimeOffset? LockedUntilUtc { get; set; }
    public int? LastStatusCode { get; set; }
    public string? LastError { get; set; }
    public string? LastResponse { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? CompletedUtc { get; set; }
    public bool IsTest { get; set; }
}
