using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Someone who asked to be emailed when a sold-out product can be bought again. They are emailed once, then the request is spent.</summary>
public class StockAlertSubscription : Entity
{
    /// <summary>The product that can be bought: a simple product or one variant (never a parent that has options).</summary>
    public Guid ProductId { get; set; }
    [PiranhaCommerce.Core.Audit.AuditMask] public required string Email { get; set; }

    /// <summary>Trimmed and lower case, so the same address in another letter case is the same request.</summary>
    public required string NormalizedEmail { get; set; }

    /// <summary>The signed-in shopper who asked, when there was one.</summary>
    public Guid? CustomerId { get; set; }

    /// <summary>A secret in the email's unsubscribe link: it can only remove this one request.</summary>
    public required string UnsubscribeToken { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? NotifiedUtc { get; set; }

    /// <summary>Set while one sender has taken this request, so two running copies of the shop never both send. Expires so a failed send is tried again.</summary>
    public DateTimeOffset? ClaimedUtc { get; set; }
}
