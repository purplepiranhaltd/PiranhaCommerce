namespace PiranhaCommerce.Catalog;

/// <summary>Links a product to a category. A product can be in several categories.</summary>
public class ProductCategory
{
    public Guid ProductId { get; set; }
    public Guid CategoryId { get; set; }
}
