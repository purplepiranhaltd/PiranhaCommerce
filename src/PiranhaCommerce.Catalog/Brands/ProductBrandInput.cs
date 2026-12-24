namespace PiranhaCommerce.Catalog;

/// <summary>Sets or clears a product's brand.</summary>
public sealed class ProductBrandInput
{
    /// <summary>The brand, or null for none.</summary>
    public Guid? BrandId { get; set; }
}
