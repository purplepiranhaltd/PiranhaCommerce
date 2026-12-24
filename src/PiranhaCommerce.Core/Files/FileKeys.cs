namespace PiranhaCommerce.Core.Files;

public static class FileKeys
{
    /// <summary>Throws <see cref="ArgumentException"/> unless the key is safe to map to a path or blob name (no traversal, no odd characters).</summary>
    public static string Validate(string key)
    {
        if (string.IsNullOrEmpty(key) || key.Length > 400) throw new ArgumentException("A file key must be 1 to 400 characters.", nameof(key));
        foreach (var segment in key.Split('/'))
        {
            if (segment.Length == 0 || segment is "." or "..") throw new ArgumentException("A file key cannot have empty, . or .. segments.", nameof(key));
            foreach (var c in segment)
                if (!(char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_')) throw new ArgumentException("A file key may only use letters, digits, . - and _ in each segment.", nameof(key));
        }
        return key;
    }
}
