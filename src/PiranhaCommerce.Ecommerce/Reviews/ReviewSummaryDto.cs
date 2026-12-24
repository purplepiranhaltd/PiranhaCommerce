namespace PiranhaCommerce.Ecommerce;

/// <param name="Distribution">How many reviews gave 1, 2, 3, 4 and 5 stars (five numbers, in that order).</param>
public sealed record ReviewSummaryDto(Guid ProductId, int Count, decimal Average, IReadOnlyList<int> Distribution);
