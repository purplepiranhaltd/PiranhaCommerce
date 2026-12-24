namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>Turns a provider's ID token into who it says someone is, or null when it cannot be trusted.</summary>
public interface IExternalIdentityVerifier
{
    Task<ExternalIdentity?> VerifyAsync(SocialProviderOptions provider, string idToken, string? nonce, CancellationToken ct = default);
}
