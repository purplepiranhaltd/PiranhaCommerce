using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Webhooks;

/// <summary>Somewhere to send events: an address, the secret the messages are signed with, and which events it wants.</summary>
[Audited]
public class WebhookEndpoint : AuditableEntity
{
    public required string Url { get; set; }
    public string? Description { get; set; }

    /// <summary>The signing key. Shown once when made or changed, never again, and never written to the audit log.</summary>
    [AuditMask] public required string Secret { get; set; }

    /// <summary>Comma-separated event types, or <c>*</c> for all of them.</summary>
    public string EventTypes { get; set; } = "*";

    public bool Active { get; set; } = true;
}
