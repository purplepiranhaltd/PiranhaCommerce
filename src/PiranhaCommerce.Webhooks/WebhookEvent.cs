using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Webhooks;

/// <summary>Something that happened, written in the same transaction as the change. The sender turns it into one delivery per interested endpoint.</summary>
public class WebhookEvent : Entity
{
    public required string Type { get; set; }
    public DateTimeOffset OccurredUtc { get; set; }

    /// <summary>The event's data, as JSON.</summary>
    public required string Payload { get; set; }

    /// <summary>True once its deliveries have been made (or it is a test, which is sent straight away).</summary>
    public bool FannedOut { get; set; }
}
