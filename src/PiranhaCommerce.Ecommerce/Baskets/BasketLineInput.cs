using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class BasketLineInput
{
    /// <summary>0 removes the line. At most <see cref="Max"/>.</summary>
    [Range(0, Max)]
    public int Quantity { get; set; }

    public const int Max = 10_000;
}
