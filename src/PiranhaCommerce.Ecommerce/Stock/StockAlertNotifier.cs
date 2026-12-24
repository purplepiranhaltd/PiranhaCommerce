using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Looks for products that are back in stock rather than listening for every kind of stock change (adjustments, cancellations, returns, transfers, imports all add stock).
/// Each waiting request is claimed with a conditional update before its email goes out, and marked done afterwards; a failed send is tried again once the claim expires.
/// </summary>
public sealed class StockAlertNotifier(PiranhaCommerceDbContext db, IEmailSender email, IOptions<EcommerceOptions> options, ILogger<StockAlertNotifier> logger, TimeProvider? time = null) : IStockAlertNotifier
{
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(10);
    private const int BatchSize = 200;

    public async Task<int> RunOnceAsync(CancellationToken ct = default)
    {
        var o = options.Value;
        var suppliers = await OnlineSupply.LocationsAsync(db, o, ct);
        var now = (time ?? TimeProvider.System).GetUtcNow();
        var stale = now - Lease;

        var due = await db.Set<StockAlertSubscription>().AsNoTracking()
            .Where(s => s.NotifiedUtc == null && (s.ClaimedUtc == null || s.ClaimedUtc < stale)
                && db.Set<StockLevel>().Any(l => l.ProductId == s.ProductId && suppliers.Contains(l.LocationId) && l.Quantity > 0)
                && db.Set<ProductListing>().Any(l => l.ProductId == s.ProductId && l.Published))
            .OrderBy(s => s.CreatedUtc).ThenBy(s => s.Id).Take(BatchSize).Select(s => new { s.Id, s.ProductId, s.Email, s.UnsubscribeToken }).ToListAsync(ct);

        var sent = 0;
        foreach (var s in due)
        {
            // Whoever's update changes the row owns it; anyone else gets 0 and moves on.
            var claimed = await db.Set<StockAlertSubscription>()
                .Where(x => x.Id == s.Id && x.NotifiedUtc == null && (x.ClaimedUtc == null || x.ClaimedUtc < stale))
                .ExecuteUpdateAsync(u => u.SetProperty(x => x.ClaimedUtc, (DateTimeOffset?)now), ct);
            if (claimed == 0) continue;

            try
            {
                var product = await db.Set<Product>().AsNoTracking().Where(p => p.Id == s.ProductId).Select(p => new { p.Name, p.Sku }).FirstOrDefaultAsync(ct);
                if (product is null) continue;
                var url = string.IsNullOrWhiteSpace(o.StockAlertUnsubscribeUrlTemplate) ? "" : o.StockAlertUnsubscribeUrlTemplate.Replace("{token}", Uri.EscapeDataString(s.UnsubscribeToken), StringComparison.Ordinal);
                await email.SendAsync(new EmailMessage(s.Email, EcommerceEmailTemplates.BackInStock, new Dictionary<string, object?>
                {
                    ["email"] = s.Email, ["productName"] = product.Name, ["sku"] = product.Sku ?? "", ["productId"] = s.ProductId.ToString(),
                    ["unsubscribeToken"] = s.UnsubscribeToken, ["unsubscribeUrl"] = url,
                }), ct);
                await db.Set<StockAlertSubscription>().Where(x => x.Id == s.Id).ExecuteUpdateAsync(u => u.SetProperty(x => x.NotifiedUtc, (DateTimeOffset?)now), ct);
                sent++;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) { logger.LogWarning(ex, "A back-in-stock email could not be sent; it will be tried again."); } // the claim expires and it is picked up again
        }
        return sent;
    }
}
