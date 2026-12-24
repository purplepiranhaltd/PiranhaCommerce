namespace PiranhaCommerce.Catalog;

/// <summary>Reading UK postcodes: just enough to tidy one up and tell a plausible one from a typo.</summary>
public static class UkPostcode
{
    private static readonly System.Text.RegularExpressions.Regex Shape =
        new("^[A-Z]{1,2}[0-9][A-Z0-9]?[0-9][A-Z]{2}$", System.Text.RegularExpressions.RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));

    /// <summary>Upper case with one space before the last three characters, or null when it does not look like a UK postcode.</summary>
    public static string? Normalise(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var squashed = new string(text.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
        return squashed.Length is >= 5 and <= 7 && Shape.IsMatch(squashed) ? squashed[..^3] + " " + squashed[^3..] : null;
    }
}
