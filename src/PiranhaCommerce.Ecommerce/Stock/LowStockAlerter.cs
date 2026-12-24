using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A product is "low" by the same measure as the Low stock page: what is on hand across every location, counting each variant on its own. Only products on sale count,
/// so a draft you are still setting up does not nag. One digest per check, not one email per product, and each product once per dip.
/// </summary>
public sealed class LowStockAlerter(PiranhaCommerceDbContext db, IStockService stock, IEmailSender email, IOptions<EcommerceOptions> options, ILogger<LowStockAlerter> logger, TimeProvider? time = null) : ILowStockAlerter
{
    public async Task<int> RunOnceAsync(CancellationToken ct = default)
    {
        var o = options.Value;
        if (o.LowStockAlertLevel is not { } level) return 0;
        var addresses = (o.AlertEmail ?? "").Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (addresses.Count == 0) return 0;

        var low = await stock.ListLowAsync(level, ct);
        var lowIds = low.Select(l => l.ProductId).ToList();
        var onSale = (await db.Set<ProductListing>().AsNoTracking().Where(l => l.Published && lowIds.Contains(l.ProductId)).Select(l => l.ProductId).ToListAsync(ct)).ToHashSet();
        var current = low.Where(l => onSale.Contains(l.ProductId)).ToList();
        var currentIds = current.Select(l => l.ProductId).ToList();

        // A product that is no longer low (restocked, withdrawn, deleted) can be told about again next time.
        await db.Set<LowStockAlertState>().Where(s => !currentIds.Contains(s.ProductId)).ExecuteDeleteAsync(ct);

        var known = (await db.Set<LowStockAlertState>().AsNoTracking().Where(s => currentIds.Contains(s.ProductId)).Select(s => s.ProductId).ToListAsync(ct)).ToHashSet();
        var now = (time ?? TimeProvider.System).GetUtcNow();
        var claimed = new List<LowStockDto>();
        foreach (var p in current.Where(p => !known.Contains(p.ProductId)))
        {
            var state = new LowStockAlertState { ProductId = p.ProductId, AlertedUtc = now };
            db.Add(state);
            try { await db.SaveChangesAsync(ct); claimed.Add(p); }
            catch (DbUpdateException) { db.Entry(state).State = EntityState.Detached; } // another copy of the shop added it first, and will send
        }
        if (claimed.Count == 0) return 0;

        var variables = new Dictionary<string, object?>
        {
            ["level"] = level.ToString("0.####", CultureInfo.InvariantCulture),
            ["count"] = claimed.Count,
            ["products"] = claimed.Select(p => (object?)new Dictionary<string, object?>
            {
                ["name"] = p.Name, ["sku"] = p.Sku ?? "", ["quantity"] = p.Quantity.ToString("0.####", CultureInfo.InvariantCulture), ["productId"] = p.ProductId.ToString(),
            }).ToList(),
        };

        var sent = 0;
        foreach (var to in addresses)
        {
            try { await email.SendAsync(new EmailMessage(to, EcommerceEmailTemplates.LowStock, variables), ct); sent++; }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) { logger.LogWarning(ex, "The low stock alert could not be sent to one alert address."); } // not the address
        }

        if (sent == 0)
        {
            // Nobody was told: forget these so the next check tries again.
            var ids = claimed.Select(p => p.ProductId).ToList();
            await db.Set<LowStockAlertState>().Where(s => ids.Contains(s.ProductId)).ExecuteDeleteAsync(ct);
            return 0;
        }
        return claimed.Count;
    }
}
