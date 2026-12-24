using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class CustomerGroupInput
{
    [Required, StringLength(100, MinimumLength = 1)] public string Name { get; set; } = "";
    [StringLength(500)] public string? Description { get; set; }

    /// <summary>Up to 2 decimal places, 0 to 100.</summary>
    [Range(typeof(decimal), "0", "100")] public decimal DiscountPercent { get; set; }
}
