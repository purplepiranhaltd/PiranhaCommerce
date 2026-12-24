namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Turns a postcode into a place, for the rule that sends an order from the location nearest the buyer. Only the postcode is given, never a
/// name or an address. Replace it by registering your own (<c>services.AddSingleton&lt;IPostcodeLocator, T&gt;()</c>) to use another service
/// or your own data. Return null when the postcode is not known; do not throw for that.
/// </summary>
public interface IPostcodeLocator
{
    Task<GeoPoint?> LocateAsync(string postcode, CancellationToken ct = default);
}
