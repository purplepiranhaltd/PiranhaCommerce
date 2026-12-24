namespace PiranhaCommerce.Customers;

/// <summary>
/// A shopper's sign-in. Kept apart from admin users on purpose: a customer can never be, or become, a staff user, and holds no
/// roles. One row per customer who has an account; customers made by staff or by a guest order have none.
/// </summary>
public class CustomerLogin
{
    public Guid CustomerId { get; set; }
    public string PasswordHash { get; set; } = "";
    public int AccessFailedCount { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset PasswordChangedUtc { get; set; }

    /// <summary>
    /// Carried in every token this sign-in issues. A token is valid only while it equals this number, and ending sessions adds one,
    /// so it is a counter rather than a clock: a token issued a moment after a revoke is not caught by it, and one issued a moment before is.
    /// Never shown to anyone.
    /// </summary>
    public int SessionVersion { get; set; }

    /// <summary>When the owner of the email address proved it (followed an emailed link, or set a password from one). Null until then.</summary>
    public DateTimeOffset? EmailVerifiedUtc { get; set; }
}
