using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ShippingService(PiranhaCommerceDbContext db, IEnumerable<IShippingRateProvider> providers) : IShippingService
{
    public async Task<IReadOnlyList<ShippingMethodDto>> ListAsync(bool activeOnly, CancellationToken ct = default)
    {
        var methods = await db.Set<ShippingMethod>().AsNoTracking().Where(m => !activeOnly || m.Active)
            .OrderBy(m => m.Position).ThenBy(m => m.Name).ThenBy(m => m.Id).ToListAsync(ct);
        return await ToDtosAsync(methods, ct);
    }

    public IReadOnlyList<ShippingProviderDto> ListProviders() => providers.Select(p => new ShippingProviderDto(p.Key, p.Title)).ToList();

    public async Task<ShippingMethodDto> CreateAsync(ShippingMethodInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        await CheckAsync(input, ct);
        var m = new ShippingMethod { Name = input.Name.Trim() };
        Apply(m, input);
        db.Add(m);
        SetRules(m.Id, input);
        await db.SaveChangesAsync(ct);
        return (await ToDtosAsync([m], ct))[0];
    }

    public async Task<ShippingMethodDto?> UpdateAsync(Guid id, ShippingMethodInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var m = await db.Set<ShippingMethod>().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (m is null) return null;
        await CheckAsync(input, ct);
        Apply(m, input);
        m.UpdatedUtc = DateTimeOffset.UtcNow;
        // Only what changed is removed or added, in the same save as the method, so the audit log shows real changes and a failed
        // save leaves the method as it was (never with its limits gone).
        var countries = input.Countries.Select(c => c.Trim().ToUpperInvariant()).ToHashSet();
        await SyncAsync(db.Set<ShippingMethodCountry>().Where(x => x.MethodId == id), x => x.CountryCode, countries, c => new ShippingMethodCountry { MethodId = id, CountryCode = c }, ct);
        await SyncAsync(db.Set<ShippingMethodZone>().Where(x => x.MethodId == id), x => x.ZoneId, input.ZoneIds.ToHashSet(), z => new ShippingMethodZone { MethodId = id, ZoneId = z }, ct);
        await SyncAsync(db.Set<ShippingMethodExcludedProduct>().Where(x => x.MethodId == id), x => x.ProductId, input.ExcludedProductIds.ToHashSet(),
            p => new ShippingMethodExcludedProduct { MethodId = id, ProductId = p }, ct);
        await SyncAsync(db.Set<ShippingMethodExcludedCategory>().Where(x => x.MethodId == id), x => x.CategoryId, input.ExcludedCategoryIds.ToHashSet(),
            c => new ShippingMethodExcludedCategory { MethodId = id, CategoryId = c }, ct);
        await db.SaveChangesAsync(ct);
        return (await ToDtosAsync([m], ct))[0];
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        => await db.DeleteTrackedAsync<ShippingMethod>(m => m.Id == id, ct) > 0;

    private void Apply(ShippingMethod m, ShippingMethodInput i)
    {
        m.Name = i.Name.Trim(); m.FreeOver = i.FreeOver; m.Active = i.Active; m.Position = i.Position;
        m.MinWeightGrams = i.MinWeightGrams; m.MaxWeightGrams = i.MaxWeightGrams; m.MinGoodsValue = i.MinGoodsValue; m.MaxGoodsValue = i.MaxGoodsValue;
        m.CustomerGroupId = i.CustomerGroupId;
        m.OptionGroup = string.IsNullOrWhiteSpace(i.OptionGroup) ? null : i.OptionGroup.Trim();
        // Left out on an update: the method keeps its provider. Left out on a new method: the only one installed, else "manual".
        var key = i.Provider?.Trim();
        if (string.IsNullOrEmpty(key))
        {
            if (db.Entry(m).State != EntityState.Detached) return;
            key = providers.Count() == 1 ? providers.First().Key : "manual";
        }
        m.Provider = ShippingProviders.Find(providers, key)?.Key
                     ?? throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.Provider), "That shipping provider is not installed.");
    }

    /// <summary>Marks the rows not wanted any more for removal and the new ones for adding; nothing is saved here.</summary>
    private async Task SyncAsync<TRow, TKey>(IQueryable<TRow> current, Func<TRow, TKey> key, HashSet<TKey> wanted, Func<TKey, TRow> make, CancellationToken ct)
        where TRow : class where TKey : notnull
    {
        var rows = await current.ToListAsync(ct);
        db.RemoveRange(rows.Where(r => !wanted.Contains(key(r))));
        var have = rows.Select(key).ToHashSet();
        foreach (var k in wanted.Where(k => !have.Contains(k))) db.Add(make(k));
    }

    private void SetRules(Guid id, ShippingMethodInput i)
    {
        foreach (var c in i.Countries.Select(c => c.Trim().ToUpperInvariant()).Distinct()) db.Add(new ShippingMethodCountry { MethodId = id, CountryCode = c });
        foreach (var z in i.ZoneIds.Distinct()) db.Add(new ShippingMethodZone { MethodId = id, ZoneId = z });
        foreach (var p in i.ExcludedProductIds.Distinct()) db.Add(new ShippingMethodExcludedProduct { MethodId = id, ProductId = p });
        foreach (var c in i.ExcludedCategoryIds.Distinct()) db.Add(new ShippingMethodExcludedCategory { MethodId = id, CategoryId = c });
    }

    /// <summary>Everything the rules name must exist.</summary>
    private async Task CheckAsync(ShippingMethodInput i, CancellationToken ct)
    {
        var zones = i.ZoneIds.Distinct().ToList();
        if (zones.Count > 0 && await db.Set<ShippingZone>().CountAsync(z => zones.Contains(z.Id), ct) != zones.Count)
            throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.ZoneIds), "One of the shipping zones does not exist.");
        var products = i.ExcludedProductIds.Distinct().ToList();
        if (products.Count > 0 && await db.Set<PiranhaCommerce.Catalog.Product>().CountAsync(p => products.Contains(p.Id), ct) != products.Count)
            throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.ExcludedProductIds), "One of the products does not exist.");
        var categories = i.ExcludedCategoryIds.Distinct().ToList();
        if (categories.Count > 0 && await db.Set<PiranhaCommerce.Catalog.Category>().CountAsync(c => categories.Contains(c.Id), ct) != categories.Count)
            throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.ExcludedCategoryIds), "One of the categories does not exist.");
        if (i.CustomerGroupId is { } g && !await db.Set<PiranhaCommerce.Customers.CustomerGroup>().AnyAsync(x => x.Id == g, ct))
            throw new PiranhaCommerceValidationException(nameof(ShippingMethodInput.CustomerGroupId), "That customer group does not exist.");
    }

    private async Task<IReadOnlyList<ShippingMethodDto>> ToDtosAsync(IReadOnlyList<ShippingMethod> methods, CancellationToken ct)
    {
        var ids = methods.Select(m => m.Id).ToList();
        var countries = await db.Set<ShippingMethodCountry>().AsNoTracking().Where(x => ids.Contains(x.MethodId)).ToListAsync(ct);
        var zones = await db.Set<ShippingMethodZone>().AsNoTracking().Where(x => ids.Contains(x.MethodId)).ToListAsync(ct);
        var products = await (from x in db.Set<ShippingMethodExcludedProduct>().AsNoTracking()
                              join p in db.Set<PiranhaCommerce.Catalog.Product>().AsNoTracking() on x.ProductId equals p.Id
                              where ids.Contains(x.MethodId)
                              select new { x.MethodId, p.Id, p.Name, p.Sku }).ToListAsync(ct);
        var categories = await (from x in db.Set<ShippingMethodExcludedCategory>().AsNoTracking()
                                join c in db.Set<PiranhaCommerce.Catalog.Category>().AsNoTracking() on x.CategoryId equals c.Id
                                where ids.Contains(x.MethodId)
                                select new { x.MethodId, c.Id, c.Name }).ToListAsync(ct);
        return methods.Select(m =>
        {
            var provider = ShippingProviders.Find(providers, m.Provider);
            return new ShippingMethodDto(m.Id, m.Name, m.Provider, m.FreeOver, m.Active, m.Position, provider?.Title, provider?.SettingsPath(m.Id))
            {
                Countries = countries.Where(c => c.MethodId == m.Id).Select(c => c.CountryCode).Order(StringComparer.Ordinal).ToList(),
                ZoneIds = zones.Where(z => z.MethodId == m.Id).Select(z => z.ZoneId).ToList(),
                MinWeightGrams = m.MinWeightGrams, MaxWeightGrams = m.MaxWeightGrams, MinGoodsValue = m.MinGoodsValue, MaxGoodsValue = m.MaxGoodsValue,
                CustomerGroupId = m.CustomerGroupId,
                ExcludedProducts = products.Where(p => p.MethodId == m.Id).OrderBy(p => p.Name).Select(p => new DiscountTargetDto(p.Id, p.Name, p.Sku)).ToList(),
                ExcludedCategories = categories.Where(c => c.MethodId == m.Id).OrderBy(c => c.Name).Select(c => new DiscountTargetDto(c.Id, c.Name)).ToList(),
                OptionGroup = m.OptionGroup,
            };
        }).ToList();
    }
}
