using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class StockAdjustmentInput : IValidatableObject
{
    public const decimal MaxMagnitude = 1_000_000_000m;

    /// <summary>Positive adds stock, negative removes it. Up to 4 decimal places; cannot be zero.</summary>
    public decimal Delta { get; set; }

    /// <summary>Location to adjust; the default location when omitted.</summary>
    public Guid? LocationId { get; set; }

    [Required, StringLength(200, MinimumLength = 1)]
    public string Reason { get; set; } = "";

    [StringLength(200)]
    public string? Reference { get; set; }

    /// <summary>
    /// Policy, not a data rule: by default an adjustment that would take stock below zero is refused. Sales channels that must
    /// record what physically happened (e.g. EPOS selling the last item the system thought was gone) pass true; the product then
    /// appears in the negative stock report until it is corrected.
    /// </summary>
    public bool AllowNegative { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Delta == 0) yield return new("Delta cannot be zero.", [nameof(Delta)]);
        if (decimal.Round(Delta, 4) != Delta) yield return new("Delta can have at most 4 decimal places.", [nameof(Delta)]);
        if (Math.Abs(Delta) > MaxMagnitude) yield return new($"Delta must be between -{MaxMagnitude:N0} and {MaxMagnitude:N0}.", [nameof(Delta)]);
    }
}
