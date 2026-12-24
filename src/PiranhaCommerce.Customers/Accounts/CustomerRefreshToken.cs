namespace PiranhaCommerce.Customers;

/// <summary>
/// A long-lived, single-use token that lets a shopper's app get a new short access token without asking for the password again. Only a hash is
/// stored. Each use replaces it with a new one in the same family; using one a second time means it was copied, so the whole family is revoked.
/// It also dies when the sign-in's session version moves on (sign out everywhere, password change or reset, switching the customer off).
/// </summary>
public class CustomerRefreshToken
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }

    /// <summary>One sign-in on one device: every token handed out by refreshing it shares this.</summary>
    public Guid FamilyId { get; set; }
    public string TokenHash { get; set; } = "";

    /// <summary>The sign-in's session version when this was issued.</summary>
    public int SessionVersion { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset ExpiresUtc { get; set; }

    /// <summary>When the first token of the family was issued, so a family cannot be refreshed for ever.</summary>
    public DateTimeOffset FamilyStartedUtc { get; set; }
    public DateTimeOffset? UsedUtc { get; set; }
    public DateTimeOffset? RevokedUtc { get; set; }

    /// <summary>The caller's User-Agent when the sign-in began (cleaned and cut short), so the shopper can tell their devices apart. No address is kept.</summary>
    public string? UserAgent { get; set; }
}
