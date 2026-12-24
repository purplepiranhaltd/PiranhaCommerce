namespace PiranhaCommerce.Ecommerce;

/// <summary>A review as its writer and staff see it.</summary>
public sealed record ReviewDto(
    Guid Id, Guid ProductId, string? ProductName, Guid CustomerId, string DisplayName, int Rating, string? Title, string? Body, ReviewStatus Status,
    bool VerifiedPurchase, DateTimeOffset CreatedUtc, DateTimeOffset? ModeratedUtc, string? ModeratedBy, string? Reply = null, DateTimeOffset? RepliedUtc = null, string? RepliedBy = null, IReadOnlyList<ReviewPhotoDto>? Photos = null);
