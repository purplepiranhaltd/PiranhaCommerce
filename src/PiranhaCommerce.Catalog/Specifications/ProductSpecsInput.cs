namespace PiranhaCommerce.Catalog;

/// <summary>Replaces the whole set of values a product has.</summary>
public sealed class ProductSpecsInput
{
    public List<Guid> ValueIds { get; set; } = [];
}
