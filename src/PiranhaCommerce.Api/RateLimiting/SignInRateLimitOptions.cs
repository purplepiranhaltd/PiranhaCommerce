namespace PiranhaCommerce.Api.RateLimiting;

/// <summary>
/// Limits password guessing per client address. Account lockout caps guesses at one account; this caps how fast
/// one client can try, including one guess each at many accounts. Bound to <c>PiranhaCommerce:RateLimit</c>.
/// </summary>
public sealed class SignInRateLimitOptions
{
    public const string SectionName = "PiranhaCommerce:RateLimit";

    /// <summary>Set false to turn the limit off (for example behind a gateway that already limits).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Sign-in attempts one client address may make in each window.</summary>
    public int SignInAttempts { get; set; } = 10;

    /// <summary>Guest baskets one client address may create in each window (a shop front on one server address creates one per visitor, so this is generous).</summary>
    public int GuestBasketAttempts { get; set; } = 120;

    /// <summary>Window length in seconds.</summary>
    public int WindowSeconds { get; set; } = 60;
}
