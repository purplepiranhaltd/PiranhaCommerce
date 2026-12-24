using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class PromotionInput
{
    [Required, RegularExpression("^[A-Za-z0-9_-]{3,40}$", ErrorMessage = "Use 3 to 40 letters, digits, - or _.")]
    public string Code { get; set; } = "";

    [StringLength(100)] public string? Name { get; set; }
    public PromotionKind Kind { get; set; }

    [Range(0.01, 1_000_000)] public decimal Value { get; set; }
    [Range(0, 1_000_000_000)] public decimal? MinSubtotal { get; set; }
    public DateTimeOffset? StartsUtc { get; set; }
    public DateTimeOffset? EndsUtc { get; set; }
    [Range(1, int.MaxValue)] public int? MaxRedemptions { get; set; }
    public bool Active { get; set; } = true;

    /// <summary>Limit the code to the members of this customer group. Empty means anyone.</summary>
    public Guid? CustomerGroupId { get; set; }
}
