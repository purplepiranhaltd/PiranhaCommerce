namespace PiranhaCommerce.Customers.SocialSignIn;

public enum SocialOutcome
{
    /// <summary>Signed in (or, for linking, linked).</summary>
    SignedIn,
    UnknownProvider,
    InvalidToken,
    NoEmail,
    AccountExists,
    SignUpDisabled,
    EmailNotVerifiedByProvider,
    TwoFactorRequired,
    TwoFactorSetupRequired,
    EmailNotVerified,
    AlreadyLinked,
    ProviderAlreadyLinked,
    Failed,
}
