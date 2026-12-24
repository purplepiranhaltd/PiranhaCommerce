namespace PiranhaCommerce.Customers;

/// <summary>Why staff sending a reset link did or did not result in an email.</summary>
public enum ResetLinkOutcome
{
    Sent,
    /// <summary>The customer is switched off, so nothing is sent.</summary>
    Inactive,
    /// <summary>Too many links were sent to them in the last hour (staff sends count too).</summary>
    RateLimited,
    /// <summary>The email provider refused it or could not be reached; the link was made but nobody received it.</summary>
    SendFailed,
}
