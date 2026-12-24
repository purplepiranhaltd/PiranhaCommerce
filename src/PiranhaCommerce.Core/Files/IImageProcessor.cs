namespace PiranhaCommerce.Core.Files;

/// <summary>
/// Reads and resizes images. Optional: with none registered the original is stored as it is and no sizes are made. A package registers its own
/// (SkiaSharp today); a host can bring its own, for example for a licence reason.
/// </summary>
public interface IImageProcessor
{
    /// <summary>The image's size, or null when this is not an image the processor can read.</summary>
    Task<(int Width, int Height)?> ReadSizeAsync(Stream content, CancellationToken ct = default);

    /// <summary>
    /// A copy that fits within <paramref name="maxWidth"/> by <paramref name="maxHeight"/> (never enlarged), turned upright by the photo's own orientation
    /// data, in the same format as the original (GIFs come out as PNG). Null when the image cannot be read.
    /// </summary>
    Task<ProcessedImage?> ResizeAsync(Stream content, int maxWidth, int maxHeight, CancellationToken ct = default);
}
