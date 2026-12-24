namespace PiranhaCommerce.IntegrationTests;

/// <summary>A fixed table of postcodes, a count of how often it was asked, and a way to make it fail.</summary>
public sealed class FakePostcodeLocator : PiranhaCommerce.Ecommerce.IPostcodeLocator
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, PiranhaCommerce.Ecommerce.GeoPoint> _known = new();
    private int _calls;

    public int Calls => Volatile.Read(ref _calls);
    public bool Throw { get; set; }

    public void Set(string postcode, double latitude, double longitude) => _known[PiranhaCommerce.Catalog.UkPostcode.Normalise(postcode)!] = new(latitude, longitude);

    public Task<PiranhaCommerce.Ecommerce.GeoPoint?> LocateAsync(string postcode, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _calls);
        if (Throw) throw new HttpRequestException("The postcode service is down.");
        return Task.FromResult<PiranhaCommerce.Ecommerce.GeoPoint?>(_known.TryGetValue(PiranhaCommerce.Catalog.UkPostcode.Normalise(postcode) ?? "", out var point) ? point : null);
    }
}
