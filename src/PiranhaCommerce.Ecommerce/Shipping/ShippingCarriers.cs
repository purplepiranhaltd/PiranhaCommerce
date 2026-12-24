namespace PiranhaCommerce.Ecommerce;

public static class ShippingCarriers
{
    public const string Placeholder = "{tracking}";

    /// <summary>The tracking link for a number, or null when the carrier has no template or there is no number.</summary>
    public static string? TrackingUrl(string? template, string? trackingNumber) =>
        string.IsNullOrWhiteSpace(template) || string.IsNullOrWhiteSpace(trackingNumber)
            ? null
            : template.Trim().Replace(Placeholder, Uri.EscapeDataString(trackingNumber.Trim()), StringComparison.Ordinal);
}
