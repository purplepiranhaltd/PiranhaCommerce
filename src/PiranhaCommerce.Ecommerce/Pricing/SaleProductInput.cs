using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class SaleProductInput
{
    /// <summary>A fixed sale price for this product. Leave out to use the sale's percentage.</summary>
    [Range(typeof(decimal), "0", "1000000000")] public decimal? Price { get; set; }
}
