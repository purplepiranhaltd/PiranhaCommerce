using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Example.Warranty;

public sealed class WarrantyInput
{
    [Range(0, 600)] public int Months { get; set; }
    [StringLength(2000)] public string? Terms { get; set; }
}
