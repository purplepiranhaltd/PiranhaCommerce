namespace PiranhaCommerce.Customers;

/// <summary>
/// A shopper's authenticator app. One row per customer: pending (<see cref="EnabledUtc"/> null) while they are setting it up, then on.
/// The key is stored as it is shown to the shopper, as authenticator apps need it back unchanged, so protect the database as you do
/// for the password hashes (a copy of the database holds the second factor too).
/// </summary>
public class CustomerTwoFactor
{
    public Guid CustomerId { get; set; }
    /// <summary>The shared key, as base32 text.</summary>
    public string SecretKey { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; }
    /// <summary>When they proved the app works by typing a code. Null while setting up: sign-in does not ask for a code until then.</summary>
    public DateTimeOffset? EnabledUtc { get; set; }
    /// <summary>The newest 30-second step a code was accepted for. A code for this step or an older one is refused, so each code works once.</summary>
    public long LastUsedStep { get; set; }
}
