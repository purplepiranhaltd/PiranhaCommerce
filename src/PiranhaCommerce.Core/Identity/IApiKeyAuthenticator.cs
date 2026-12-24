namespace PiranhaCommerce.Core.Identity;

/// <summary>Checks a key presented to the API. Used by the API's sign-in; not for pages.</summary>
public interface IApiKeyAuthenticator
{
    /// <summary>Null for anything that is not a live key.</summary>
    Task<ApiKeyIdentity?> AuthenticateAsync(string presented, CancellationToken ct = default);
}
