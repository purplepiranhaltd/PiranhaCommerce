using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class SaleInput
{
    [Required, StringLength(200)] public string Name { get; set; } = "";
    public DateTimeOffset StartsUtc { get; set; }
    /// <summary>The sale is over from this moment. Must be after the start.</summary>
    public DateTimeOffset EndsUtc { get; set; }
    public bool Enabled { get; set; } = true;
    /// <summary>0 to 100, up to 2 decimal places.</summary>
    [Range(typeof(decimal), "0", "100")] public decimal Percent { get; set; }
    public bool AllProducts { get; set; }
}
