using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class PriceBreaksInput
{
    /// <summary>The product's whole list: a PUT replaces it. At most 20; one per quantity and group.</summary>
    [MaxLength(20)] public List<PriceBreakInput> Breaks { get; set; } = [];
}
