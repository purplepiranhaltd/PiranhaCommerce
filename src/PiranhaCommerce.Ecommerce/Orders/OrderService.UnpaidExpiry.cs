using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Ecommerce;

internal sealed partial class OrderService : IUnpaidOrderExpiry
{
    public const string ExpiryActor = "system (unpaid order expired)";
    private const int ExpiryBatch = 100;

    public async Task<int> ExpireAsync(TimeSpan olderThan, CancellationToken ct = default)
    {
        if (olderThan <= TimeSpan.Zero) return 0; // never "everything"
        var cutoff = DateTimeOffset.UtcNow - olderThan;
        var expired = 0;
        var skipped = new HashSet<Guid>();
        while (!ct.IsCancellationRequested)
        {
            // Zero-total orders (fully covered by a promotion) never had anything to pay, so they are not "unpaid".
            var ids = await db.Set<Order>().AsNoTracking()
                .Where(o => o.Stage == OrderStage.Placed && o.CreatedUtc < cutoff && o.Total > 0 && !skipped.Contains(o.Id)
                            && !db.Set<Payment>().Any(p => p.OrderId == o.Id))
                .OrderBy(o => o.CreatedUtc).Select(o => o.Id).Take(ExpiryBatch).ToListAsync(ct);
            if (ids.Count == 0) break;
            foreach (var id in ids)
            {
                try
                {
                    if (await ChangeStageCoreAsync(id, OrderStage.Cancelled, ExpiryActor, onlyIfUnpaid: true, ct) is not null) expired++;
                }
                catch (PiranhaCommerceConflictException) { skipped.Add(id); } // paid, moved on, or shipped meanwhile: not ours to cancel
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    skipped.Add(id); // never loop on one that keeps failing; it is tried again on the next pass
                    logger.LogWarning(ex, "Unpaid order {OrderId} could not be expired.", id);
                }
            }
        }
        return expired;
    }
}
