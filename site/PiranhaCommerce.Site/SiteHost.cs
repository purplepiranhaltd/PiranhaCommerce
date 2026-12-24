namespace PiranhaCommerce.Site;

public static class SiteHost
{
    /// <summary>True for docs.example.com and the like: the host that serves the documentation at its root.</summary>
    public static bool IsDocsHost(string? host) => host is not null && host.StartsWith("docs.", StringComparison.OrdinalIgnoreCase);
}
