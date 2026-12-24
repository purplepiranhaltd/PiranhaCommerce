namespace PiranhaCommerce.Core.Identity;

/// <summary>Settings under <c>PiranhaCommerce:Branding</c>.</summary>
public sealed class BrandingOptions
{
    public const string SectionName = "PiranhaCommerce:Branding";

    /// <summary>
    /// Show the attribution notice in the admin and the sample shop. On by default, and the licence requires it unless you hold a Commercial Licence.
    /// A shop front you build yourself shows the notice itself.
    /// </summary>
    public bool ShowAttribution { get; set; } = true;
}
