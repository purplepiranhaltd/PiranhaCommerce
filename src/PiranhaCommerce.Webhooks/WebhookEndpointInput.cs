using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Webhooks;

public sealed class WebhookEndpointInput
{
    /// <summary>Where to send events: https://, or http:// for localhost only.</summary>
    [Required, StringLength(500, MinimumLength = 8)] public string Url { get; set; } = "";
    [StringLength(200)] public string? Description { get; set; }

    /// <summary>Event types to receive. Empty or <c>*</c> means all of them.</summary>
    [MaxLength(100)] public List<string> EventTypes { get; set; } = [];
    public bool Active { get; set; } = true;
}
