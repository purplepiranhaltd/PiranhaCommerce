using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Tax.Manual;

public sealed class TaxRuleInput
{
    /// <summary>The class the rule is for. Empty means the default class.</summary>
    public Guid? TaxClassId { get; set; }
    [Required, RegularExpression(@"^(\*|[A-Za-z]{2})$", ErrorMessage = "Use a two-letter country code such as GB, or * for every other country.")]
    public string CountryCode { get; set; } = "";
    [Required, StringLength(50, MinimumLength = 1)] public string Name { get; set; } = "";
    [Range(0, 100)] public decimal Rate { get; set; }
}
