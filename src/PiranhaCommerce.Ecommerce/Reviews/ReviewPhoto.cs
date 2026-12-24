using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A picture a shopper attached to their review. It is shown to shoppers only while its review is approved, so staff see every photo before the public does.
/// The file lives in the file store under <c>reviews/{reviewId}/{photoId}</c>; the database holds only this row.
/// </summary>
public class ReviewPhoto : Entity
{
    public Guid ReviewId { get; set; }
    public required string ContentType { get; set; }
    public string? FileName { get; set; }
    public long SizeBytes { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }

    /// <summary>The smaller sizes made, as comma separated longest sides.</summary>
    public string Sizes { get; set; } = "";
    public string? SizeContentType { get; set; }
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
}
