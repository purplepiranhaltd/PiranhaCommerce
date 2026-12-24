namespace PiranhaCommerce.Ecommerce;

/// <summary>One shopper's "this review was helpful". A shopper has at most one per review, and none on their own.</summary>
public class ReviewHelpfulVote
{
    public Guid ReviewId { get; set; }
    public Guid CustomerId { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
