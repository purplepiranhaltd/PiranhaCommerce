using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A shipping method and its rules. Saving replaces everything: the rule fields left out are cleared (only <see cref="Provider"/> is kept when left out),
/// so send back what <see cref="ShippingMethodDto"/> gave when changing one thing.
/// </summary>
public sealed class ShippingMethodInput : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 1)] public string Name { get; set; } = "";
    /// <summary>The provider that prices the method (see <c>GET /configuration/shipping-providers</c>). Left out: the only one installed, or "manual".</summary>
    [StringLength(50)] public string? Provider { get; set; }
    [Range(0, 1_000_000_000)] public decimal? FreeOver { get; set; }
    public bool Active { get; set; } = true;
    [Range(0, 10_000)] public int Position { get; set; }

    /// <summary>Only to these countries (two letters) and <see cref="ZoneIds"/>. Both empty: everywhere the provider prices.</summary>
    [MaxLength(300)] public List<string> Countries { get; set; } = [];
    /// <summary>Only to these shipping zones. A zone drawn by postcode only matches once the buyer has given a postcode.</summary>
    [MaxLength(100)] public List<Guid> ZoneIds { get; set; } = [];
    [Range(0, 100_000_000)] public int? MinWeightGrams { get; set; }
    [Range(0, 100_000_000)] public int? MaxWeightGrams { get; set; }
    /// <summary>The goods after discounts, as for "free over".</summary>
    [Range(0, 1_000_000_000)] public decimal? MinGoodsValue { get; set; }
    [Range(0, 1_000_000_000)] public decimal? MaxGoodsValue { get; set; }
    /// <summary>Only for signed-in members of this group.</summary>
    public Guid? CustomerGroupId { get; set; }
    /// <summary>Not offered when the basket holds any of these products.</summary>
    [MaxLength(500)] public List<Guid> ExcludedProductIds { get; set; } = [];
    /// <summary>Not offered when the basket holds a product in any of these categories or their sub-categories.</summary>
    [MaxLength(100)] public List<Guid> ExcludedCategoryIds { get; set; } = [];
    /// <summary>Methods with the same name here show as one choice in the shipping options: the cheapest of them.</summary>
    [StringLength(50)] public string? OptionGroup { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Countries.Any(c => !System.Text.RegularExpressions.Regex.IsMatch(c ?? "", "^[A-Za-z]{2}$")))
            yield return new("Use two-letter country codes such as GB.", [nameof(Countries)]);
        if (MinWeightGrams is { } minW && MaxWeightGrams is { } maxW && maxW < minW)
            yield return new("The most it can weigh must be at least the least.", [nameof(MaxWeightGrams)]);
        if (MinGoodsValue is { } minV && MaxGoodsValue is { } maxV && maxV < minV)
            yield return new("The highest basket value must be at least the lowest.", [nameof(MaxGoodsValue)]);
    }
}
