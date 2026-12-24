namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>Bound to <c>PiranhaCommerce:Customers:Social</c>.</summary>
public sealed class SocialSignInOptions
{
    public const string SectionName = "PiranhaCommerce:Customers:Social";

    /// <summary>See <see cref="SocialAccountMatching"/>. Default <c>Never</c>.</summary>
    public SocialAccountMatching AccountMatching { get; set; } = SocialAccountMatching.Never;

    /// <summary>
    /// Whether someone with no shop account can make one by signing in with a social account. Off by default. Needs the provider to say
    /// the address is verified, so nobody can claim an address they do not own.
    /// </summary>
    public bool AllowSignUp { get; set; }

    /// <summary>The providers, by a short name used in the address (<c>google</c>, <c>microsoft</c>, <c>apple</c>). Nothing happens until one is set.</summary>
    public Dictionary<string, SocialProviderOptions> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
