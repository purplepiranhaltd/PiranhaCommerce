using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Requests are listed in an export and removed on erasure, matched by account or by email address (any letter case).</summary>
internal sealed class StockAlertCustomerData(PiranhaCommerceDbContext db) : ICustomerDataContributor
{
    public string Name => "stockAlerts";

    private IQueryable<StockAlertSubscription> Of(CustomerSubject s)
    {
        var email = s.Email.Trim().ToLowerInvariant();
        return db.Set<StockAlertSubscription>().Where(x => x.CustomerId == s.CustomerId || x.NormalizedEmail == email);
    }

    public Task<IReadOnlyList<string>> CheckErasureAsync(CustomerSubject subject, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>([]);

    public async Task<object?> ExportAsync(CustomerSubject subject, CancellationToken ct = default)
    {
        var rows = await Of(subject).AsNoTracking().OrderBy(x => x.CreatedUtc).Select(x => new { x.ProductId, x.Email, x.CreatedUtc, x.NotifiedUtc }).ToListAsync(ct);
        return rows.Count == 0 ? null : rows;
    }

    public async Task<int> EraseAsync(CustomerSubject subject, CancellationToken ct = default) => await Of(subject).ExecuteDeleteAsync(ct);
}
