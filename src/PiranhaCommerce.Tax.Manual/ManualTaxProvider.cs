using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Tax.Manual;

/// <summary>The provider: reads the rate table. It only reads its own table, so it needs no PrepareAsync.</summary>
internal sealed class ManualTaxProvider(PiranhaCommerceDbContext db, IEnumerable<AdminPageAssembly> adminPages) : ITaxProvider
{
    public string Key => "manual";
    public string Title => "Manual rates";
    // The page is in the admin package: without it there is nothing to link to.
    public string? SettingsPath => adminPages.Any(p => p.Assembly.GetName().Name == "PiranhaCommerce.Tax.Manual.Admin") ? "/admin/tax-manual/rates" : null;

    public async Task<TaxResult?> CalculateAsync(TaxRequest request, object? prepared, CancellationToken ct = default) =>
        ManualTaxRates.Calculate(await db.Set<TaxRule>().AsNoTracking().ToListAsync(ct), request);

    public async Task<IReadOnlyDictionary<Guid, decimal>> RatesAsync(string countryCode, IReadOnlyCollection<Guid> taxClassIds, CancellationToken ct = default)
    {
        var rules = await db.Set<TaxRule>().AsNoTracking().ToListAsync(ct);
        return taxClassIds.Distinct().ToDictionary(id => id, id => ManualTaxRates.RuleFor(rules, id, countryCode)?.Rate ?? 0m);
    }
}
