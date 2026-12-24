using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>The wishlist part of an export and an erasure: what the person saved is listed, and deleted on erasure.</summary>
internal sealed class WishlistCustomerData(PiranhaCommerceDbContext db) : ICustomerDataContributor
{
    public string Name => "wishlist";

    public Task<IReadOnlyList<string>> CheckErasureAsync(CustomerSubject subject, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>([]);

    public async Task<object?> ExportAsync(CustomerSubject subject, CancellationToken ct = default)
    {
        var items = await db.Set<WishlistItem>().AsNoTracking().Where(i => i.CustomerId == subject.CustomerId).OrderBy(i => i.AddedUtc)
            .Select(i => new { i.ProductId, i.AddedUtc, i.PriceWhenAdded }).ToListAsync(ct);
        return items.Count == 0 ? null : items;
    }

    public async Task<int> EraseAsync(CustomerSubject subject, CancellationToken ct = default) =>
        await db.Set<WishlistItem>().Where(i => i.CustomerId == subject.CustomerId).ExecuteDeleteAsync(ct);
}
