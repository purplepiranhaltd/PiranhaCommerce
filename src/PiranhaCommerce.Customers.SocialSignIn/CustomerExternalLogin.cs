namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>A social account linked to a shop customer. The provider's own id is what is matched, never the email address, which can change and need not match the shop's.</summary>
public class CustomerExternalLogin
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CustomerId { get; set; }

    /// <summary>The provider's name in the configuration, lower case.</summary>
    public string Provider { get; set; } = "";

    /// <summary>The provider's permanent id for the account (the token's <c>sub</c>).</summary>
    public string Subject { get; set; } = "";

    /// <summary>The address on the social account when it was linked. For display only.</summary>
    public string? Email { get; set; }

    public DateTimeOffset LinkedUtc { get; set; }
    public DateTimeOffset? LastUsedUtc { get; set; }
}
