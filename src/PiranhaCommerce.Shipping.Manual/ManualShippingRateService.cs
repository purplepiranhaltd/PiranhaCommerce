using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Shipping.Manual;

internal sealed class ManualShippingRateService(PiranhaCommerceDbContext db) : IManualShippingRateService
{
    public async Task<IReadOnlyList<ManualShippingRateDto>?> GetRatesAsync(Guid shippingMethodId, CancellationToken ct = default)
    {
        if (!await db.Set<ShippingMethod>().AnyAsync(m => m.Id == shippingMethodId, ct)) return null;
        return await db.Set<ManualShippingRate>().AsNoTracking().Where(r => r.ShippingMethodId == shippingMethodId)
            .OrderBy(r => r.CountryCode).ThenBy(r => r.ZoneId).ThenBy(r => r.MinWeightGrams).ThenBy(r => r.MinGoodsValue).ThenBy(r => r.Id)
            .Select(r => new ManualShippingRateDto(r.Id, r.CountryCode ?? "", r.MinWeightGrams, r.MaxWeightGrams, r.Price, r.ZoneId,
                r.ZoneId == null ? null : db.Set<ShippingZone>().Where(z => z.Id == r.ZoneId).Select(z => z.Name).FirstOrDefault(),
                r.MinGoodsValue, r.MaxGoodsValue, r.PercentOfGoods, r.PerKg)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ManualShippingRateDto>?> SetRatesAsync(Guid shippingMethodId, ManualShippingRatesInput input, CancellationToken ct = default)
    {
        if (input.Rates is null || input.Rates.Count > 200) throw new PiranhaCommerceValidationException(nameof(ManualShippingRatesInput.Rates), "Give at most 200 rates.");
        foreach (var r in input.Rates) ModelValidator.ValidateOrThrow(r); // the list is not walked by the validator, so each row is
        if (ManualShippingRates.Problem(input.Rates) is { } problem) throw new PiranhaCommerceValidationException(nameof(ManualShippingRatesInput.Rates), problem);
        var zoneIds = input.Rates.Where(r => r.ZoneId is not null).Select(r => r.ZoneId!.Value).Distinct().ToList();
        if (zoneIds.Count > 0 && await db.Set<ShippingZone>().CountAsync(z => zoneIds.Contains(z.Id), ct) != zoneIds.Count)
            throw new PiranhaCommerceValidationException(nameof(ManualShippingRatesInput.Rates), "One of the zones does not exist.");
        var provider = await db.Set<ShippingMethod>().AsNoTracking().Where(m => m.Id == shippingMethodId).Select(m => m.Provider).FirstOrDefaultAsync(ct);
        if (provider is null) return null;
        if (!string.Equals(provider, ManualShippingRateProvider.ProviderKey, StringComparison.OrdinalIgnoreCase))
            throw new PiranhaCommerceValidationException(nameof(ManualShippingRatesInput.Rates), "This method is priced by another shipping provider, not by manual rates.");

        var strategy = db.Database.CreateExecutionStrategy();
        var found = await strategy.ExecuteInTransactionAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                // Touch the method row first: two simultaneous replacements then run one after the other instead of mixing their rows.
                var touched = await db.Set<ShippingMethod>().Where(m => m.Id == shippingMethodId).ExecuteUpdateAsync(s => s.SetProperty(m => m.UpdatedUtc, (DateTimeOffset?)DateTimeOffset.UtcNow), token);
                if (touched == 0) return false;
                await db.DeleteTrackedAsync<ManualShippingRate>(r => r.ShippingMethodId == shippingMethodId, token);
                foreach (var r in input.Rates)
                    db.Add(new ManualShippingRate
                    {
                        ShippingMethodId = shippingMethodId, CountryCode = r.ZoneId is null ? r.CountryCode!.ToUpperInvariant() : null, ZoneId = r.ZoneId,
                        MinWeightGrams = r.MinWeightGrams, MaxWeightGrams = r.MaxWeightGrams, MinGoodsValue = r.MinGoodsValue, MaxGoodsValue = r.MaxGoodsValue,
                        Price = r.Price, PercentOfGoods = r.PercentOfGoods, PerKg = r.PerKg,
                    });
                await db.SaveChangesAsync(token);
                return true;
            },
            async token => await db.Set<ManualShippingRate>().AsNoTracking().CountAsync(r => r.ShippingMethodId == shippingMethodId, token) == input.Rates.Count,
            ct);
        return found ? await GetRatesAsync(shippingMethodId, ct) : null;
    }
}
