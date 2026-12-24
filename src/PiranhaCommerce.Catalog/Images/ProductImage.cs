using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Files;

namespace PiranhaCommerce.Catalog;

/// <summary>A picture of a product (or of a variant). The bytes live in the <see cref="IFileStore"/>; this row says what they are and where they sit in the gallery.</summary>
[Audited]
public class ProductImage : Entity
{
    public Guid ProductId { get; set; }
    public required string ContentType { get; set; }
    public string? FileName { get; set; }
    public long SizeBytes { get; set; }

    /// <summary>Null when no image processor is installed (nothing was able to read it).</summary>
    public int? Width { get; set; }
    public int? Height { get; set; }
    public string? AltText { get; set; }

    /// <summary>0 is the main image.</summary>
    public int Position { get; set; }

    /// <summary>The sizes made at upload, as comma separated longest sides (for example <c>160,480</c>). Empty when none were.</summary>
    public string Sizes { get; set; } = "";

    /// <summary>The content type of the made sizes (the original's, except a GIF comes out as PNG).</summary>
    public string? SizeContentType { get; set; }

    public DateTimeOffset CreatedUtc { get; set; }
}
