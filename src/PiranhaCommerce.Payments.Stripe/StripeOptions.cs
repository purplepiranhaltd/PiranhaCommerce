namespace PiranhaCommerce.Payments.Stripe;

/// <summary>
/// Stripe settings (section <c>PiranhaCommerce:Stripe</c>). Keep the two secrets out of source control: user secrets in development, the host's
/// secret store (environment variables, Key Vault) in production.
/// </summary>
public sealed class StripeOptions
{
    public const string SectionName = "PiranhaCommerce:Stripe";

    /// <summary>The secret (or restricted) API key, sk_test_... or sk_live_.... Never sent to the browser, never logged.</summary>
    public string? SecretKey { get; set; }

    /// <summary>The webhook endpoint's signing secret, whsec_.... With none set every webhook is rejected.</summary>
    public string? WebhookSecret { get; set; }

    /// <summary>Where Stripe sends the shopper after paying. Set by you, never by the caller, so it cannot be turned into an open redirect. May contain {CHECKOUT_SESSION_ID}.</summary>
    public string? SuccessUrl { get; set; }

    /// <summary>Where Stripe sends the shopper if they back out.</summary>
    public string? CancelUrl { get; set; }

    public string ApiBaseUrl { get; set; } = "https://api.stripe.com";

    /// <summary>Where evidence documents are uploaded.</summary>
    public string FilesBaseUrl { get; set; } = "https://files.stripe.com";

    /// <summary>Pinned so the responses this code reads do not change under it when the account's default version moves.</summary>
    public string? ApiVersion { get; set; } = "2024-06-20";

    /// <summary>How far a webhook's timestamp may be from now. Stops an old captured webhook being replayed.</summary>
    public int WebhookToleranceSeconds { get; set; } = 300;
}
