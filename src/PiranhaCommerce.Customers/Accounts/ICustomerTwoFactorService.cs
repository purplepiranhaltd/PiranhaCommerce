namespace PiranhaCommerce.Customers;

/// <summary>A shopper's own two-factor sign-in. Every method works on the customer id from the token, never one from the request.</summary>
public interface ICustomerTwoFactorService
{
    /// <summary>Null when there is no such customer.</summary>
    Task<TwoFactorStatusDto?> GetStatusAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>
    /// Starts (or restarts) setting it up and returns the key. Nothing changes at sign-in until <see cref="EnableAsync"/> succeeds.
    /// Null when the customer cannot have it (no password sign-in, or inactive); refused when it is already on.
    /// </summary>
    Task<TwoFactorSetupDto?> BeginSetupAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>Turns it on once a current code from the app is typed, and returns the recovery codes. Null when the code is wrong or setup was not started.</summary>
    Task<IReadOnlyList<string>?> EnableAsync(Guid customerId, string code, CancellationToken ct = default);

    /// <summary>Turns it off. Needs the password and a current code (or a recovery code), counted like a sign-in. False when either is wrong.</summary>
    Task<bool> DisableAsync(Guid customerId, string password, string code, CancellationToken ct = default);

    /// <summary>Replaces the recovery codes (the old ones stop working). Needs a current code. Null when it is wrong or two-factor is off.</summary>
    Task<IReadOnlyList<string>?> RegenerateRecoveryCodesAsync(Guid customerId, string code, CancellationToken ct = default);

    /// <summary>The customer a still-valid setup token belongs to (the token is not used up), or null.</summary>
    Task<Guid?> CheckSetupTokenAsync(string setupToken, CancellationToken ct = default);

    /// <summary>
    /// The second step of signing in, for a shop that asks for the code on its own page. <paramref name="challenge"/> came back with
    /// <see cref="SignInStatus.TwoFactorRequired"/> from the password step. A wrong code counts toward the lockout like a wrong password and
    /// leaves the challenge usable until it runs out or the account locks; a right one spends it. Anything that is not a live challenge is <see cref="SignInStatus.Invalid"/>.
    /// </summary>
    Task<SignInResult> CompleteChallengeAsync(string challenge, string code, CancellationToken ct = default);

    /// <summary>Whether the challenge is still live (not used, not run out), so a page can say "try the code again" rather than "start over".</summary>
    Task<bool> CheckChallengeAsync(string challenge, CancellationToken ct = default);

    /// <summary>
    /// Uses the token up and returns the sign-in it stands for (the shopper proved their password to get it), so the caller can issue their
    /// token. Null when it was already used or has run out.
    /// </summary>
    Task<SignInResult?> CompleteSetupSignInAsync(string setupToken, CancellationToken ct = default);
}
