namespace PiranhaCommerce.Customers;

public interface ICustomerRefreshService
{
    /// <summary>The shopper's devices that can still refresh. A device whose access token is still running but which has no refresh token is not listed.</summary>
    Task<IReadOnlyList<ShopperSessionDto>> ListSessionsAsync(Guid customerId, Guid? currentSessionId = null, CancellationToken ct = default);

    /// <summary>Ends one device's chain. False when it is not one of this customer's live sessions.</summary>
    Task<bool> EndSessionAsync(Guid customerId, Guid sessionId, CancellationToken ct = default);

    /// <summary>Ends every session, access tokens included, and returns the new session version for the new token of whoever asked. Null if the customer is gone.</summary>
    Task<PasswordChangeResult?> SignOutEverywhereAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>
    /// Starts a new refresh family for a sign-in that has just succeeded and returns the token (shown once, never stored). Null when refresh
    /// tokens are switched off (<c>RefreshTokenDays</c> is 0).
    /// </summary>
    Task<IssuedRefreshToken?> IssueRefreshTokenAsync(Guid customerId, int sessionVersion, string? userAgent = null, CancellationToken ct = default);

    /// <summary>
    /// Swaps a refresh token for the next one. Null for anything that is not a live token: unknown, expired, revoked, from before sessions were
    /// ended, or for a customer who can no longer sign in. A token used twice revokes its whole family.
    /// </summary>
    Task<RefreshResult?> RefreshAsync(string refreshToken, CancellationToken ct = default);

    /// <summary>Ends the sign-in this token belongs to on its device. Says nothing about whether the token was real.</summary>
    Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken ct = default);
}
