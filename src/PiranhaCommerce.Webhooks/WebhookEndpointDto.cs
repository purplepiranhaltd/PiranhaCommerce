namespace PiranhaCommerce.Webhooks;

/// <param name="Secret">Only filled in when the endpoint is made or its secret is changed. Keep it: it is not shown again.</param>
public sealed record WebhookEndpointDto(
    Guid Id, string Url, string? Description, IReadOnlyList<string> EventTypes, bool Active, string SecretHint, DateTimeOffset CreatedUtc,
    string? Secret = null);
