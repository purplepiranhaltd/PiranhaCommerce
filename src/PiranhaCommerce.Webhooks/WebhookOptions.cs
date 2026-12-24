namespace PiranhaCommerce.Webhooks;

public sealed class WebhookOptions
{
    public const string SectionName = "PiranhaCommerce:Webhooks";

    /// <summary>How often the background sender looks for events to send, in seconds. 0 turns the background sender off (events are still recorded).</summary>
    public int PollSeconds { get; set; } = 10;

    /// <summary>Attempts before a delivery is given up on and marked failed (it can still be sent again by hand).</summary>
    public int MaxAttempts { get; set; } = 8;

    /// <summary>Events, and deliveries that are finished, are deleted after this many days.</summary>
    public int RetentionDays { get; set; } = 30;

    /// <summary>Allow plain http:// addresses (otherwise only https://, with http allowed for localhost). For development only.</summary>
    public bool AllowInsecureUrls { get; set; }
}
