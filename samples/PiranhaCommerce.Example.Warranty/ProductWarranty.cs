namespace PiranhaCommerce.Example.Warranty;

/// <summary>Warranty terms for a product. Lives in its own schema; deleted with the product.</summary>
public class ProductWarranty
{
    public Guid ProductId { get; set; }
    public int Months { get; set; }
    public string? Terms { get; set; }
}
