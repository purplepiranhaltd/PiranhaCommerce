namespace PiranhaCommerce.Web.SampleData;

/// <summary>Settings under "PiranhaCommerce:SampleData". Off unless a host turns it on.</summary>
public sealed class SampleDataOptions
{
    public const string SectionName = "PiranhaCommerce:SampleData";

    /// <summary>Fills an empty shop with the sample cosmetics catalogue at startup. For development and demonstrations only.</summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Whether the three sample shoppers can sign in, with the password in <c>SampleCatalogue</c>. That password is public, so this is off unless a host
    /// turns it on (local development does). When off, any sign-in they have is removed at every start, and their names are put back: on a shop anyone
    /// can reach, a shared account lets one visitor change it or lock the others out. Visitors can register accounts of their own.
    /// </summary>
    public bool ShopperSignIn { get; set; }
}
