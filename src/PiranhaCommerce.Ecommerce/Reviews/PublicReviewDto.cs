namespace PiranhaCommerce.Ecommerce;

/// <summary>What shoppers see: no email, no customer id.</summary>
public sealed record PublicReviewDto(Guid Id, string DisplayName, int Rating, string? Title, string? Body, bool VerifiedPurchase, DateTimeOffset CreatedUtc, string? Reply = null, DateTimeOffset? RepliedUtc = null, int HelpfulCount = 0, bool VotedByMe = false, IReadOnlyList<ReviewPhotoDto>? Photos = null);
