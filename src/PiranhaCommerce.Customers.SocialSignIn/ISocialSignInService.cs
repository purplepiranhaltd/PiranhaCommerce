namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>
/// Signing in with, linking and unlinking social accounts. The storefront API uses this, and so can a server-rendered shop that
/// receives the provider's ID token itself (as the Petalwick sample does).
/// </summary>
public interface ISocialSignInService
{
    /// <summary>What the shop offers, by name.</summary>
    IReadOnlyList<ExternalProviderDto> Providers { get; }

    /// <summary>Signs in with a provider's ID token. See the shoppers guide for which outcome means what. Never throws for a bad token.</summary>
    Task<SocialSignInOutcome> SignInAsync(string provider, string idToken, string? nonce, string? code, CancellationToken ct = default);

    /// <summary>Adds a social account to a customer who is already signed in. Idempotent for the same account.</summary>
    Task<SocialSignInOutcome> LinkAsync(Guid customerId, string provider, string idToken, string? nonce, CancellationToken ct = default);

    Task<bool> UnlinkAsync(Guid customerId, string provider, CancellationToken ct = default);

    Task<IReadOnlyList<LinkedIdentityDto>> LinkedAsync(Guid customerId, CancellationToken ct = default);
}
