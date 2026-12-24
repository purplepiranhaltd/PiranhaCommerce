using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ReviewUpdateInput
{
    [Range(1, 5)] public int Rating { get; set; }
    [StringLength(100)] public string? Title { get; set; }
    [StringLength(4000)] public string? Body { get; set; }
    [StringLength(50)] public string? DisplayName { get; set; }
}
