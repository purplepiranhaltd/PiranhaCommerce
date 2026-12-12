namespace PiranhaCommerce.Api;

/// <summary>Bound from <c>PiranhaCommerce:Api</c>. The interactive API reference page.</summary>
public sealed class PiranhaCommerceApiOptions
{
    public const string SectionName = "PiranhaCommerce:Api";

    /// <summary>
    /// Serve the interactive API reference at <see cref="ReferencePath"/>. Left unset it is on in Development and off everywhere else.
    /// The OpenAPI document itself (<c>/openapi/v1.json</c>) is always served.
    /// </summary>
    public bool? Reference { get; set; }

    /// <summary>Where the reference page is served.</summary>
    public string ReferencePath { get; set; } = "/scalar";
}
