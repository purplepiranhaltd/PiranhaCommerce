using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Tax.Manual;

/// <summary>Stops a tax class that rates use from being deleted.</summary>
internal sealed class ManualTaxClassUsage(PiranhaCommerceDbContext db) : ITaxClassUsage
{
    public Task<bool> IsUsedAsync(Guid taxClassId, CancellationToken ct = default) => db.Set<TaxRule>().AnyAsync(r => r.TaxClassId == taxClassId, ct);
}
