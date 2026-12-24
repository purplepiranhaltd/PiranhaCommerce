using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IReviewPhotoService
{
    /// <summary>
    /// Adds a photo to the customer's own review. Null when they have no such review. A validation error for a file that is too big, not an image, or one too many.
    /// With review approval on, the review goes back to waiting for staff, because there is something new to read.
    /// </summary>
    Task<ReviewPhotoDto?> AddAsync(Guid customerId, Guid reviewId, Stream content, string? fileName, CancellationToken ct = default);

    /// <summary>Takes a photo off the customer's own review (the review goes back to waiting when approval is on). False when it is not theirs.</summary>
    Task<bool> DeleteOwnAsync(Guid customerId, Guid reviewId, Guid photoId, CancellationToken ct = default);

    /// <summary>Staff take a photo off any review, without touching the review's state. False when there is no such photo.</summary>
    [RequiresPermission(Permissions.ReviewsModerate)]
    Task<bool> DeleteAsync(Guid reviewId, Guid photoId, CancellationToken ct = default);

    /// <summary>The photo for a shop page: only when its review is approved and its product is on sale.</summary>
    Task<ImageFile?> OpenPublicAsync(Guid photoId, int? width, CancellationToken ct = default);

    /// <summary>The photo for the review's own writer, whatever the review's state. Null when it is not theirs.</summary>
    Task<ImageFile?> OpenOwnAsync(Guid customerId, Guid photoId, int? width, CancellationToken ct = default);

    /// <summary>The photo for staff, whatever the review's state.</summary>
    Task<ImageFile?> OpenAnyAsync(Guid photoId, int? width, CancellationToken ct = default);
}
