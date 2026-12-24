using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class ProductVariantInput
{
    /// <summary>One value id for every option of the parent.</summary>
    public List<Guid> ValueIds { get; set; } = [];

    [StringLength(100)]
    public string? Sku { get; set; }

    /// <summary>Empty means the parent's price.</summary>
    [Range(typeof(decimal), "0", "999999999")]
    public decimal? Price { get; set; }
}
