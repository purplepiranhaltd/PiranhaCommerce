namespace PiranhaCommerce.Site;

/// <summary>Settings under "Site". All optional: the site works as it is on one host, with the docs under /docs.</summary>
public sealed class SiteOptions
{
    public const string SectionName = "Site";

    /// <summary>Where the documentation lives when it is on its own host (for example https://docs.piranhacommerce.com). Empty serves it under /docs on this host.</summary>
    public string? DocsBaseUrl { get; set; }

    /// <summary>The promotional site's address, for the link back from the docs host. Empty hides the link.</summary>
    public string? HomeUrl { get; set; }

    /// <summary>The address of a running sample shop to link to ("See the demo"). Empty hides the link.</summary>
    public string? DemoUrl { get; set; }

    /// <summary>The address to email to ask for a Commercial Licence. Empty shows the pricing page without an email link.</summary>
    public string? LicenceEmail { get; set; }

    /// <summary>Where the docs Markdown is. Empty finds the "docs" folder beside the app, or the repository's docs/public.</summary>
    public string? DocsPath { get; set; }
}
