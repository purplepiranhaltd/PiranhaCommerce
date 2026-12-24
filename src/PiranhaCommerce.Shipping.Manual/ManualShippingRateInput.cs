using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Shipping.Manual;

public sealed class ManualShippingRateInput : IValidatableObject
{
    /// <summary>The destination country, or * for every other country. Give this or <see cref="ZoneId"/>, not both.</summary>
    [RegularExpression(@"^(\*|[A-Za-z]{2})$", ErrorMessage = "Use a two-letter country code such as GB, or * for every other country.")]
    public string? CountryCode { get; set; }

    /// <summary>A shipping zone (countries, or postcode areas). Give this or <see cref="CountryCode"/>, not both.</summary>
    public Guid? ZoneId { get; set; }
    [Range(0, 100_000_000)] public int MinWeightGrams { get; set; }
    [Range(1, 100_000_000)] public int? MaxWeightGrams { get; set; }
    [Range(0, 1_000_000_000)] public decimal MinGoodsValue { get; set; }
    [Range(0.01, 1_000_000_000)] public decimal? MaxGoodsValue { get; set; }
    [Range(0, 1_000_000)] public decimal Price { get; set; }
    [Range(0, 100)] public decimal PercentOfGoods { get; set; }
    [Range(0, 1_000_000)] public decimal PerKg { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hasCountry = !string.IsNullOrWhiteSpace(CountryCode);
        if (hasCountry == (ZoneId is not null))
            yield return new ValidationResult("Give a country or a zone for each rate, not both and not neither.", [nameof(CountryCode)]);
    }
}
