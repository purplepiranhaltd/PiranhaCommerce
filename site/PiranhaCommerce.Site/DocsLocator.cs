namespace PiranhaCommerce.Site;

internal static class DocsLocator
{
    public static string Find(IHostEnvironment env, IConfiguration config)
    {
        var configured = config[$"{SiteOptions.SectionName}:{nameof(SiteOptions.DocsPath)}"];
        if (!string.IsNullOrWhiteSpace(configured)) return configured;
        foreach (var candidate in new[]
                 {
                     Path.Combine(AppContext.BaseDirectory, "docs"),
                     Path.Combine(env.ContentRootPath, "docs"),
                     Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "docs", "public")),
                 })
            if (File.Exists(Path.Combine(candidate, "sections.json"))) return candidate;
        return Path.Combine(AppContext.BaseDirectory, "docs");
    }
}
