namespace PiranhaCommerce.Catalog;

/// <summary>One chosen value of a variant: exactly one row per option of the parent.</summary>
public class ProductVariantValue
{
    public Guid ProductId { get; set; }
    public Guid OptionId { get; set; }
    public Guid OptionValueId { get; set; }
}
