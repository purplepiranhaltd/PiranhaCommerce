using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class BasketHousekeeper(PiranhaCommerceDbContext db) : IBasketHousekeeper
{
    /// <summary>Per statement, so a large backlog never holds one long lock.</summary>
    private const int BatchSize = 500;

    public async Task<int> RemoveAbandonedAsync(TimeSpan olderThan, CancellationToken ct = default)
    {
        if (olderThan <= TimeSpan.Zero) return 0; // never "everything"
        var cutoff = DateTimeOffset.UtcNow - olderThan;
        var total = 0;
        while (true)
        {
            // Last touched = last change, or creation for a basket never changed. The status is part of the delete itself, so a basket
            // checked out a moment ago is not removed.
            var ids = await db.Set<Basket>().AsNoTracking()
                .Where(b => b.Status == BasketStatus.Open && (b.UpdatedUtc ?? b.CreatedUtc) < cutoff)
                .OrderBy(b => b.CreatedUtc).Select(b => b.Id).Take(BatchSize).ToListAsync(ct);
            if (ids.Count == 0) return total;
            var deleted = await db.Set<Basket>()
                .Where(b => ids.Contains(b.Id) && b.Status == BasketStatus.Open && (b.UpdatedUtc ?? b.CreatedUtc) < cutoff)
                .ExecuteDeleteAsync(ct);
            total += deleted;
            if (deleted == 0) return total; // nothing left that qualifies (they were all touched meanwhile)
        }
    }
}
