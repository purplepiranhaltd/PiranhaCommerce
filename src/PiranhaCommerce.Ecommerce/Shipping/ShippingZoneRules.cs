using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

public static class ShippingZoneRules
{
    public const string Everywhere = "*";

    /// <summary>A postcode as compared: upper case with no spaces or hyphens. Empty when none was given.</summary>
    public static string NormalizePostcode(string? postcode) =>
        new((postcode ?? "").Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    /// <summary>Whether a (normalised) prefix covers a (normalised) postcode. See <see cref="ShippingZoneRegionInput.PostcodePrefixes"/> for the rule about letters-only prefixes.</summary>
    public static bool PrefixMatches(string prefix, string postcode)
    {
        if (prefix.Length == 0) return true;
        if (!postcode.StartsWith(prefix, StringComparison.Ordinal)) return false;
        return !prefix.All(char.IsLetter) || (postcode.Length > prefix.Length && char.IsDigit(postcode[prefix.Length]));
    }

    /// <summary>
    /// The zone a destination belongs to, or null. The longest postcode start that matches wins, then a zone holding the whole country, then the zone for
    /// everywhere else. Without a postcode only a whole country (or everywhere) can match.
    /// </summary>
    public static Guid? Resolve(IReadOnlyList<ShippingZoneRegion> regions, string countryCode, string? postcode)
    {
        var code = (countryCode ?? "").ToUpperInvariant();
        var normalized = NormalizePostcode(postcode);
        var inCountry = regions.Where(r => r.CountryCode == code).ToList();
        var byPrefix = inCountry.Where(r => r.Prefix.Length > 0 && PrefixMatches(r.Prefix, normalized)).OrderByDescending(r => r.Prefix.Length).FirstOrDefault();
        if (byPrefix is not null) return byPrefix.ZoneId;
        var whole = inCountry.FirstOrDefault(r => r.Prefix.Length == 0);
        if (whole is not null) return whole.ZoneId;
        return regions.FirstOrDefault(r => r.CountryCode == Everywhere)?.ZoneId;
    }

    public static async Task<Guid?> ResolveAsync(PiranhaCommerceDbContext db, string countryCode, string? postcode, CancellationToken ct)
    {
        var code = (countryCode ?? "").ToUpperInvariant();
        var regions = await db.Set<ShippingZoneRegion>().AsNoTracking().Where(r => r.CountryCode == code || r.CountryCode == Everywhere).ToListAsync(ct);
        return Resolve(regions, code, postcode);
    }
}
