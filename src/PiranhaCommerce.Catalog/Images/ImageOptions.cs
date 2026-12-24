using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class ImageOptions
{
    public const string SectionName = "PiranhaCommerce:Images";

    /// <summary>The biggest upload accepted, in bytes (default 10 MB).</summary>
    [Range(1024, 200_000_000)]
    public int MaxBytes { get; set; } = 10 * 1024 * 1024;

    /// <summary>Images one product can have.</summary>
    [Range(1, 500)]
    public int MaxPerProduct { get; set; } = 20;

    /// <summary>Sizes to make at upload, as comma separated longest sides in pixels. An image is never enlarged. Needs an image processor package.</summary>
    public string Sizes { get; set; } = "160,480,1024";

    public IReadOnlyList<int> SizeList() => Sizes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(s => int.TryParse(s, out var n) ? n : 0).Where(n => n is >= 16 and <= 8000).Distinct().Order().ToList();
}
