namespace PiranhaCommerce.Api.Auth;

/// <summary>
/// Issues sign-in tokens for shoppers. These are deliberately not interchangeable with staff tokens: they use a different
/// audience and a different signing key (derived from the staff key), so the staff API refuses them and the storefront API
/// refuses staff tokens.
/// </summary>
public interface ICustomerTokenIssuer
{
    /// <summary><paramref name="sessionVersion"/> is the sign-in's current version: the token dies when sessions are ended.</summary>
    /// <param name="sessionId">The device's refresh family, carried as the <c>sid</c> claim so a device can be told which of its sessions is the current one.</param>
    TokenResponse Issue(Guid customerId, string email, int sessionVersion, Guid? sessionId = null);
}
