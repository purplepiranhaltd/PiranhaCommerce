using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class GroupPriceInput
{
    [Range(typeof(decimal), "0", "1000000000")] public decimal Price { get; set; }
}
