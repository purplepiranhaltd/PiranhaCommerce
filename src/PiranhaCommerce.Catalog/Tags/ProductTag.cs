namespace PiranhaCommerce.Catalog;

/// <summary>Says a product has this tag. Held on the main product, never on a variant.</summary>
public class ProductTag
{
    public Guid ProductId { get; set; }
    public Guid TagId { get; set; }
}
