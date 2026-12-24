using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class PriceBreakInput : IValidatableObject
{
    /// <summary>2 or more (one is the normal price).</summary>
    [Range(2, 1_000_000)] public int MinQuantity { get; set; }
    /// <summary>Unit price at this quantity. Give this or <see cref="Percent"/>.</summary>
    [Range(typeof(decimal), "0", "1000000000")] public decimal? Price { get; set; }
    /// <summary>Percentage off the regular price, above 0 and up to 100, at most 2 decimal places.</summary>
    [Range(typeof(decimal), "0.01", "100")] public decimal? Percent { get; set; }
    /// <summary>Only for members of this customer group; empty for everyone.</summary>
    public Guid? GroupId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if ((Price is null) == (Percent is null)) yield return new ValidationResult("Give either a price or a percentage.", [nameof(Price)]);
        if (Price is { } p && decimal.Round(p, 4) != p) yield return new ValidationResult("A price can have at most 4 decimal places.", [nameof(Price)]);
        if (Percent is { } c && decimal.Round(c, 2) != c) yield return new ValidationResult("The percentage can have at most 2 decimal places.", [nameof(Percent)]);
    }
}
