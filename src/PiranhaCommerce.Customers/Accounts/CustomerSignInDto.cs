namespace PiranhaCommerce.Customers;

/// <summary>Never carries the password hash or the session version.</summary>
public sealed record CustomerSignInDto(
    Guid CustomerId, SignInState State, bool HasSignIn, bool CustomerActive, DateTimeOffset? LockedUntil, int FailedAttempts,
    DateTimeOffset? CreatedUtc, DateTimeOffset? PasswordChangedUtc, DateTimeOffset? EmailVerifiedUtc, bool TwoFactorEnabled = false);
