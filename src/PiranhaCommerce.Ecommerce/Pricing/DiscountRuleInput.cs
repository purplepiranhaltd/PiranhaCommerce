using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class DiscountRuleInput : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 1)] public string Name { get; set; } = "";
    /// <summary>Empty for an automatic discount.</summary>
    [RegularExpression("^[A-Za-z0-9_-]{3,40}$", ErrorMessage = "Use 3 to 40 letters, digits, - or _.")] public string? Code { get; set; }
    public DiscountKind Kind { get; set; }
    [Range(typeof(decimal), "0", "1000000")] public decimal Value { get; set; }
    [Range(1, 100)] public int? BuyQuantity { get; set; }
    [Range(1, 100)] public int? GetQuantity { get; set; }
    public bool AllProducts { get; set; }
    [MaxLength(500)] public List<Guid> ProductIds { get; set; } = [];
    [MaxLength(100)] public List<Guid> CategoryIds { get; set; } = [];
    [Range(typeof(decimal), "0", "1000000000")] public decimal? MinSubtotal { get; set; }
    public DateTimeOffset? StartsUtc { get; set; }
    public DateTimeOffset? EndsUtc { get; set; }
    [Range(0, 10_000)] public int Priority { get; set; }
    public DiscountStacking Stacking { get; set; }
    [Range(1, int.MaxValue)] public int? MaxRedemptions { get; set; }
    [Range(1, 1_000_000)] public int? MaxPerCustomer { get; set; }
    public Guid? CustomerGroupId { get; set; }
    public bool Active { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        switch (Kind)
        {
            case DiscountKind.PercentOff:
                if (Value is <= 0 or > 100 || decimal.Round(Value, 2) != Value) yield return new("Give a percentage above 0 and up to 100, with at most 2 decimal places.", [nameof(Value)]);
                break;
            case DiscountKind.AmountOff:
                if (Value <= 0 || decimal.Round(Value, 2) != Value) yield return new("Give an amount above 0, with at most 2 decimal places.", [nameof(Value)]);
                break;
            case DiscountKind.BuyXGetY:
                if (Value is <= 0 or > 100 || decimal.Round(Value, 2) != Value) yield return new("Give the percentage off the free or cheaper items: above 0 and up to 100 (100 is free).", [nameof(Value)]);
                if (BuyQuantity is null || GetQuantity is null) yield return new("Say how many to buy and how many to get.", [nameof(BuyQuantity)]);
                break;
            case DiscountKind.FreeShipping:
                break;
            default:
                yield return new("Choose what the discount does.", [nameof(Kind)]);
                break;
        }
        if (Kind != DiscountKind.BuyXGetY && (BuyQuantity is not null || GetQuantity is not null)) yield return new("How many to buy and get only applies to buy-X-get-Y.", [nameof(BuyQuantity)]);
        if (!AllProducts && ProductIds.Count == 0 && CategoryIds.Count == 0 && Kind != DiscountKind.FreeShipping)
            yield return new("Choose what it applies to: everything, or some products or categories.", [nameof(AllProducts)]);
        if (AllProducts && (ProductIds.Count > 0 || CategoryIds.Count > 0)) yield return new("A discount on everything cannot also name products or categories.", [nameof(AllProducts)]);
        if (StartsUtc is { } s && EndsUtc is { } e && e <= s) yield return new("The end must be after the start.", [nameof(EndsUtc)]);
        if (MinSubtotal is { } m && decimal.Round(m, 2) != m) yield return new("The minimum can have at most 2 decimal places.", [nameof(MinSubtotal)]);
    }
}
