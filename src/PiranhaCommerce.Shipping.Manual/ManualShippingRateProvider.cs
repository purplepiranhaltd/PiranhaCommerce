using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Shipping.Manual;

/// <summary>The provider: reads the method's rows and works out the price. It only reads its own table, so it needs no PrepareAsync.</summary>
internal sealed class ManualShippingRateProvider(PiranhaCommerceDbContext db) : IShippingRateProvider
{
    public const string ProviderKey = "manual";

    public string Key => ProviderKey;
    public string Title => "Manual rates";
    public string? SettingsPath(Guid shippingMethodId) => $"/admin/shipping-manual/methods/{shippingMethodId}/rates";

    public async Task<decimal?> PriceAsync(ShippingRateRequest request, CancellationToken ct = default)
    {
        var parcel = request.Parcel;
        var rates = await db.Set<ManualShippingRate>().AsNoTracking().Where(r => r.ShippingMethodId == parcel.ShippingMethodId).ToListAsync(ct);
        if (rates.Count == 0) return null;
        var zone = rates.Any(r => r.ZoneId is not null) ? await ShippingZoneRules.ResolveAsync(db, parcel.CountryCode, parcel.PostalCode, ct) : null;
        return ManualShippingRates.PriceFor(rates, parcel.CountryCode, parcel.WeightGrams, request.GoodsValue, zone);
    }
}
