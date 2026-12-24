namespace PiranhaCommerce.Core.Identity;

/// <summary>
/// The one place an admin email and password are checked, for the sign-in page and the API token endpoint alike, so both enforce
/// the same lockout. Failed attempts are counted with atomic database updates: a burst of simultaneous guesses cannot slip past
/// the limit through lost updates, a correct password is refused once the lock has landed, and simultaneous correct sign-ins cannot
/// refuse each other. Guesses already in flight when the lock lands are still evaluated, so rate limiting remains the defence against bursts.
/// </summary>
public interface ICredentialChecker
{
    /// <param name="code">The six-digit code from the authenticator app, or a recovery code. Only needed when the person has two-factor sign-in on.</param>
    Task<CredentialResult> CheckAsync(string email, string password, string? code = null, CancellationToken ct = default);
}
