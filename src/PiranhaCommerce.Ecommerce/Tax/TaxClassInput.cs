using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class TaxClassInput
{
    [Required, StringLength(50, MinimumLength = 1)] public string Name { get; set; } = "";

    /// <summary>Make this the default class. A default cannot be turned off here: make another class the default instead.</summary>
    public bool IsDefault { get; set; }
}
