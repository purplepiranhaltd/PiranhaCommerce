namespace PiranhaCommerce.Catalog;

/// <summary>Replaces the full set of categories a product belongs to.</summary>
public sealed class ProductCategoriesInput
{
    public List<Guid> CategoryIds { get; set; } = [];
}
