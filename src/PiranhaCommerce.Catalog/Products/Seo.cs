using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Catalog;

public static class Seo
{
    /// <summary>Lower-cases and trims a slug; null when empty. A validation error unless it is lower case letters and digits joined by single hyphens.</summary>
    public static string? NormalizeSlug(string? slug, string field = "Slug")
    {
        var s = slug?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(s)) return null;
        if (s.Length > 200 || !System.Text.RegularExpressions.Regex.IsMatch(s, "^[a-z0-9]+(-[a-z0-9]+)*$"))
            throw new PiranhaCommerceValidationException(field, "Use lower case letters and digits, with single hyphens between words (for example blue-cotton-tee).");
        return s;
    }
}
