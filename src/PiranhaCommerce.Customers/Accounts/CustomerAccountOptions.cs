namespace PiranhaCommerce.Customers;

/// <summary>Bound to <c>PiranhaCommerce:Customers</c>.</summary>
public sealed class CustomerAccountOptions
{
    public const string SectionName = "PiranhaCommerce:Customers";

    public int MaxFailedAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
    public int MinPasswordLength { get; set; } = 10;

    /// <summary>How long a password-reset link works.</summary>
    public int ResetTokenMinutes { get; set; } = 60;

    /// <summary>Most reset emails sent to one customer in an hour, so the form cannot be used to flood someone's inbox.</summary>
    public int MaxResetEmailsPerHour { get; set; } = 5;

    /// <summary>
    /// Link put in the email, for example <c>https://shop.example.com/reset?email={email}&amp;token={token}</c>. The storefront serves
    /// that page and posts the values to <c>/auth/reset-password</c>. When empty the email carries the token itself.
    /// </summary>
    public string? ResetUrlTemplate { get; set; }

    /// <summary>
    /// When true a shopper who registers must follow an emailed link before they can sign in (and registering returns no token). Off by default.
    /// Existing sign-ins count as verified when this feature was added, so turning it on locks nobody out. Resetting a password with an emailed
    /// link also verifies the address, since receiving it is the proof.
    /// </summary>
    public bool RequireVerifiedEmail { get; set; }

    /// <summary>How long a verification link works.</summary>
    public int VerifyTokenMinutes { get; set; } = 1440;

    /// <summary>Like <see cref="ResetUrlTemplate"/>: the page the verification email links to, with <c>{token}</c> and <c>{email}</c>. It posts them to <c>/auth/verify-email</c>.</summary>
    public string? VerifyUrlTemplate { get; set; }

    /// <summary>
    /// How long a shopper's refresh token lasts after each use (so someone who keeps using the shop stays signed in). 0 switches refresh tokens off:
    /// shoppers then sign in again when the short access token ends.
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(0, 3650)]
    public int RefreshTokenDays { get; set; } = 30;

    /// <summary>The longest a sign-in on one device can be kept going by refreshing, however often it is used.</summary>
    [System.ComponentModel.DataAnnotations.Range(1, 3650)]
    public int RefreshTokenMaxDays { get; set; } = 180;

    /// <summary>
    /// When true every shopper must use two-factor sign-in with a password: one who has not set it up is asked to, at their next sign-in, before
    /// they get a token. Off by default (shoppers may turn it on themselves). Sessions already signed in carry on until they end.
    /// </summary>
    public bool RequireTwoFactor { get; set; }

    /// <summary>The name an authenticator app shows beside the shopper's code. Set it to the shop's name.</summary>
    public string TwoFactorIssuer { get; set; } = "Shop";
}
