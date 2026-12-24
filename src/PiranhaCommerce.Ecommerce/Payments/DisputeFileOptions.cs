namespace PiranhaCommerce.Ecommerce;

/// <summary>Settings (section <c>PiranhaCommerce:Ecommerce:DisputeFiles</c>).</summary>
public sealed class DisputeFileOptions
{
    public const string SectionName = "PiranhaCommerce:Ecommerce:DisputeFiles";

    /// <summary>The largest single document. Stripe takes up to 5 MB.</summary>
    public long MaxBytes { get; set; } = 5 * 1024 * 1024;

    /// <summary>All of a dispute's documents together. Stripe refuses evidence over 4.5 MB in all.</summary>
    public long MaxTotalBytes { get; set; } = 4_500_000;
}
