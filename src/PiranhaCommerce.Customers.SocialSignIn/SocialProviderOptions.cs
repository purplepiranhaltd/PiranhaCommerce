namespace PiranhaCommerce.Customers.SocialSignIn;

public sealed class SocialProviderOptions
{
    /// <summary>Shown to shoppers, for example "Google".</summary>
    public string? DisplayName { get; set; }

    /// <summary>The provider's OpenID Connect address, which has <c>/.well-known/openid-configuration</c> under it. For Google, <c>https://accounts.google.com</c>.</summary>
    public string Authority { get; set; } = "";

    /// <summary>The issuer a token must carry, when it differs from the one in the provider's configuration (some multi-tenant providers). Usually left out.</summary>
    public string? Issuer { get; set; }

    /// <summary>Your app's client ids at this provider. A token made for any other app is refused, however genuine it is.</summary>
    public List<string> ClientIds { get; set; } = [];
}
