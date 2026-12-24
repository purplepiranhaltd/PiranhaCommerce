namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Tells the zone pages how many of a provider's rates use each zone (the manual package's rate rows, for one). Register with
/// <c>services.AddScoped&lt;IShippingZoneUsage, T&gt;()</c>; every one registered is asked and the counts are added up.
/// A provider that keeps zone ids should also stop a used zone being deleted (a restricting foreign key does that).
/// </summary>
public interface IShippingZoneUsage
{
    Task<IReadOnlyDictionary<Guid, int>> CountAsync(IReadOnlyCollection<Guid> zoneIds, CancellationToken ct = default);
}
