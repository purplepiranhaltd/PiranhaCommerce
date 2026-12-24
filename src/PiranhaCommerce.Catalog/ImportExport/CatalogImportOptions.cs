using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class CatalogImportOptions
{
    public const string SectionName = "PiranhaCommerce:Catalog:Import";

    /// <summary>Rows (products and variants) in one import file.</summary>
    [Range(1, 100_000)]
    public int MaxRows { get; set; } = 5000;

    /// <summary>The biggest file accepted, in bytes (default 10 MB).</summary>
    [Range(1024, 200_000_000)]
    public int MaxBytes { get; set; } = 10 * 1024 * 1024;
}
