using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class GenerateVariantsInput
{
    /// <summary>The price for every variant made; empty means the parent's price.</summary>
    [Range(typeof(decimal), "0", "999999999")]
    public decimal? Price { get; set; }
}
