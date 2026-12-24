namespace PiranhaCommerce.Core.Identity;

public static class ApiKeyFormat
{
    /// <summary>Every key starts with this, so it is recognised among tokens and picked up by secret scanners.</summary>
    public const string Marker = "pck_";

    /// <summary>The address a service account is given; staff lists leave these out.</summary>
    public const string ServiceDomain = "@apikeys.invalid";

    public static bool LooksLikeKey(string? value) => value is not null && value.StartsWith(Marker, StringComparison.Ordinal);
}
