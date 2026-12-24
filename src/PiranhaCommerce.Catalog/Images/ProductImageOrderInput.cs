namespace PiranhaCommerce.Catalog;

public sealed class ProductImageOrderInput
{
    /// <summary>Every image of the product, in the order wanted; the first is the main image.</summary>
    public List<Guid> ImageIds { get; set; } = [];
}
