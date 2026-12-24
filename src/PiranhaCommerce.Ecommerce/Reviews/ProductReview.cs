using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A signed-in customer's rating and comment on a product. Reviews belong to the parent product (not to one variant). Only approved reviews are shown to shoppers.
/// Text is stored exactly as written, as plain text: whoever shows it must escape it.
/// </summary>
[Audited]
public class ProductReview : AuditableEntity
{
    /// <summary>The product reviewed: always the parent when the product has variants.</summary>
    public Guid ProductId { get; set; }
    public Guid CustomerId { get; set; }
    [AuditMask] public required string DisplayName { get; set; }
    public int Rating { get; set; }
    public string? Title { get; set; }
    [AuditMask] public string? Body { get; set; }
    public ReviewStatus Status { get; set; }

    /// <summary>Whether the reviewer had bought the product (or one of its variants) in an order that was not cancelled, when they wrote it.</summary>
    public bool VerifiedPurchase { get; set; }
    public DateTimeOffset? ModeratedUtc { get; set; }
    public string? ModeratedBy { get; set; }

    /// <summary>The shop's answer to the review: one per review, plain text. Shoppers see it with the review once the review is approved.</summary>
    public string? Reply { get; set; }
    public DateTimeOffset? RepliedUtc { get; set; }
    public string? RepliedBy { get; set; }
}
