using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ShippingCarrierInput : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 1)] public string Name { get; set; } = "";

    /// <summary>For example <c>https://www.royalmail.com/track-your-item#/tracking-results/{tracking}</c>.</summary>
    [StringLength(500)] public string? TrackingUrlTemplate { get; set; }
    public bool Active { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(TrackingUrlTemplate)) yield break;
        var template = TrackingUrlTemplate.Trim();
        if (!template.Contains(ShippingCarriers.Placeholder, StringComparison.Ordinal))
            yield return new ValidationResult($"The tracking link must contain {ShippingCarriers.Placeholder} where the tracking number goes.", [nameof(TrackingUrlTemplate)]);
        else if (!Uri.TryCreate(template.Replace(ShippingCarriers.Placeholder, "X"), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            yield return new ValidationResult("The tracking link must be a web address starting with http:// or https://.", [nameof(TrackingUrlTemplate)]);
    }
}
