using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>
/// Checks an OpenID Connect ID token the way the specification asks: a signature from one of the provider's published keys (asymmetric
/// only), the right issuer, one of OUR client ids as the audience, not expired, and the nonce if the caller sent one.
/// </summary>
internal sealed class OidcIdentityVerifier(IOidcConfigurationSource configurations) : IExternalIdentityVerifier
{
    private static readonly string[] Algorithms =
        [SecurityAlgorithms.RsaSha256, SecurityAlgorithms.RsaSha384, SecurityAlgorithms.RsaSha512, SecurityAlgorithms.EcdsaSha256, SecurityAlgorithms.EcdsaSha384, SecurityAlgorithms.EcdsaSha512];

    private static readonly JsonWebTokenHandler Handler = new();

    public async Task<ExternalIdentity?> VerifyAsync(SocialProviderOptions provider, string idToken, string? nonce, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(idToken) || idToken.Length > 8192 || !Handler.CanReadToken(idToken)) return null;
        var manager = configurations.For(provider.Authority);
        for (var attempt = 0; attempt < 2; attempt++)
        {
            OpenIdConnectConfiguration config;
            try { config = await manager.GetConfigurationAsync(ct); }
            catch (Exception) { return null; } // the provider cannot be reached: nobody signs in, and nothing is trusted by default

            var result = await Handler.ValidateTokenAsync(idToken, new TokenValidationParameters
            {
                ValidIssuer = provider.Issuer ?? config.Issuer,
                ValidAudiences = provider.ClientIds,
                IssuerSigningKeys = config.SigningKeys,
                ValidAlgorithms = Algorithms,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                RequireSignedTokens = true,
                RequireExpirationTime = true,
                ClockSkew = TimeSpan.FromMinutes(2),
            });
            if (!result.IsValid)
            {
                // A key the provider has just started using: fetch its keys again once, then try once more.
                if (attempt == 0 && result.Exception is SecurityTokenSignatureKeyNotFoundException) { manager.RequestRefresh(); continue; }
                return null;
            }

            var jwt = (JsonWebToken)result.SecurityToken;
            string? Claim(string type) => jwt.Claims.FirstOrDefault(c => c.Type == type)?.Value;
            if (nonce is { Length: > 0 } && !string.Equals(Claim("nonce"), nonce, StringComparison.Ordinal)) return null;
            if (Claim("sub") is not { Length: > 0 } subject) return null;
            // Providers send this as a boolean or as the text "true" (Apple), and some leave it out.
            var verified = string.Equals(Claim("email_verified"), "true", StringComparison.OrdinalIgnoreCase);
            return new ExternalIdentity(subject, Claim("email"), verified, Claim("given_name"), Claim("family_name"));
        }
        return null;
    }
}
