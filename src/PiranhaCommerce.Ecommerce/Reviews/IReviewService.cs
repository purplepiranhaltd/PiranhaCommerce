using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IReviewService
{
    /// <summary>Approved reviews and the summary. Null when the product does not exist or is not published.</summary>
    Task<PublicReviewsDto?> ListPublicAsync(Guid productId, int? page, int? pageSize, CancellationToken ct = default);

    /// <summary>The same, with <c>VotedByMe</c> filled in for this signed-in shopper.</summary>
    Task<PublicReviewsDto?> ListPublicAsync(Guid productId, int? page, int? pageSize, Guid? customerId, CancellationToken ct = default);

    /// <summary>
    /// Marks a review helpful, or takes the mark back. Doing either twice changes nothing and still succeeds. Null when the review is not one shoppers can see
    /// (it does not exist, is not approved, or its product is not on sale). A validation error for the shopper's own review.
    /// </summary>
    Task<ReviewHelpfulDto?> SetHelpfulAsync(Guid customerId, Guid reviewId, bool helpful, CancellationToken ct = default);

    Task<ReviewSummaryDto?> SummaryAsync(Guid productId, CancellationToken ct = default);

    /// <summary>The number of approved reviews and their average for each of the given products (parent products: that is where reviews are kept). A product with none is left out.</summary>
    Task<IReadOnlyDictionary<Guid, (int Count, decimal Average)>> SummariesAsync(IReadOnlyCollection<Guid> productIds, CancellationToken ct = default);

    /// <summary>
    /// Adds the customer's review. Conflict when they have already reviewed this product; validation error when the product is not published.
    /// Pending until staff approve it, unless the shop has switched approval off.
    /// </summary>
    Task<ReviewDto> CreateAsync(Guid customerId, ReviewInput input, CancellationToken ct = default);

    /// <summary>Changes the customer's own review (it goes back to pending when approval is on). Null when they have none on that product.</summary>
    Task<ReviewDto?> UpdateOwnAsync(Guid customerId, Guid reviewId, ReviewUpdateInput input, CancellationToken ct = default);

    Task<bool> DeleteOwnAsync(Guid customerId, Guid reviewId, CancellationToken ct = default);
    Task<IReadOnlyList<ReviewDto>> ListOwnAsync(Guid customerId, CancellationToken ct = default);

    Task<PagedResult<ReviewDto>> ListAsync(ReviewStatus? status, Guid? productId, int? page, int? pageSize, CancellationToken ct = default);
    [RequiresPermission(Permissions.ReviewsModerate)]
    Task<ReviewDto?> SetStatusAsync(Guid reviewId, ReviewStatus status, string? actor, CancellationToken ct = default);
    [RequiresPermission(Permissions.ReviewsModerate)]
    Task<bool> DeleteAsync(Guid reviewId, CancellationToken ct = default);

    /// <summary>Sets (or replaces) the shop's reply to a review, whatever its status; shoppers see it once the review is approved. Null when there is no such review. A validation error for an empty reply.</summary>
    [RequiresPermission(Permissions.ReviewsModerate)]
    Task<ReviewDto?> SetReplyAsync(Guid reviewId, string body, string? actor, CancellationToken ct = default);

    /// <summary>Removes the reply. Null when there is no such review; removing a reply that is not there is not an error.</summary>
    [RequiresPermission(Permissions.ReviewsModerate)]
    Task<ReviewDto?> DeleteReplyAsync(Guid reviewId, CancellationToken ct = default);
}
