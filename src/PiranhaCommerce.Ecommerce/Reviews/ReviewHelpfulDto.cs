namespace PiranhaCommerce.Ecommerce;

/// <param name="VotedByMe">Whether the signed-in shopper asking has marked it helpful (always false for anyone else).</param>
public sealed record ReviewHelpfulDto(Guid ReviewId, int HelpfulCount, bool VotedByMe);
