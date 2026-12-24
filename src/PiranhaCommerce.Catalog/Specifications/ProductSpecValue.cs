namespace PiranhaCommerce.Catalog;

/// <summary>Says a product has this value. A product can have several values of one attribute (a cream suits "Dry" and "Sensitive" skin). Held on the main product, never on a variant.</summary>
public class ProductSpecValue
{
    public Guid ProductId { get; set; }
    public Guid ValueId { get; set; }
}
