using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class StockAlertService(PiranhaCommerceDbContext db, IOptions<EcommerceOptions> options) : IStockAlertService
{
    /// <summary>The most products one address can be waiting for at once: nobody can use the shop to flood an inbox.</summary>
    public const int MaxWaitingPerAddress = 25;

    public async Task SubscribeAsync(StockAlertInput input, Guid? customerId, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var email = input.Email.Trim();
        var normalized = email.ToLowerInvariant();

        if (!await db.Set<ProductListing>().AsNoTracking().AnyAsync(l => l.ProductId == input.ProductId && l.Published, ct))
            throw new PiranhaCommerceValidationException(nameof(StockAlertInput.ProductId), "That product cannot be asked about.");
        if (await ProductVariants.HasOptionsAsync(db, input.ProductId, ct))
            throw new PiranhaCommerceValidationException(nameof(StockAlertInput.ProductId), "Choose one of the product's variants.");
        if (await StockAlerts.IsAvailableAsync(db, options.Value, input.ProductId, ct))
            throw new PiranhaCommerceConflictException("This is in stock now.");

        var existing = await db.Set<StockAlertSubscription>().FirstOrDefaultAsync(s => s.ProductId == input.ProductId && s.NormalizedEmail == normalized, ct);
        if (existing is not null)
        {
            if (existing.NotifiedUtc is not null) { existing.NotifiedUtc = null; existing.ClaimedUtc = null; await db.SaveChangesAsync(ct); }
            return;
        }
        if (await db.Set<StockAlertSubscription>().CountAsync(s => s.NormalizedEmail == normalized && s.NotifiedUtc == null, ct) >= MaxWaitingPerAddress)
            throw new PiranhaCommerceConflictException("This address is already waiting for as many products as it can.");

        db.Add(new StockAlertSubscription
        {
            ProductId = input.ProductId, Email = email, NormalizedEmail = normalized, CustomerId = customerId, CreatedUtc = DateTimeOffset.UtcNow,
            UnsubscribeToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant(),
        });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); } // the same request arrived at the same moment: it is recorded either way
    }

    public async Task<bool> UnsubscribeAsync(string token, CancellationToken ct = default) =>
        !string.IsNullOrWhiteSpace(token) && token.Length <= 64 && await db.Set<StockAlertSubscription>().Where(s => s.UnsubscribeToken == token).ExecuteDeleteAsync(ct) > 0;

    public async Task<IReadOnlyList<StockAlertDemandDto>> DemandAsync(CancellationToken ct = default)
    {
        var suppliers = await OnlineSupply.LocationsAsync(db, options.Value, ct);
        var waiting = await db.Set<StockAlertSubscription>().AsNoTracking().Where(s => s.NotifiedUtc == null)
            .GroupBy(s => s.ProductId).Select(g => new { ProductId = g.Key, N = g.Count() }).OrderByDescending(x => x.N).Take(500).ToListAsync(ct);
        var ids = waiting.Select(w => w.ProductId).ToList();
        var products = await db.Set<Product>().AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name, p.Sku }).ToListAsync(ct);
        var stock = await db.Set<StockLevel>().AsNoTracking().Where(l => ids.Contains(l.ProductId) && suppliers.Contains(l.LocationId))
            .GroupBy(l => l.ProductId).Select(g => new { g.Key, Quantity = g.Sum(l => l.Quantity) }).ToDictionaryAsync(x => x.Key, x => x.Quantity, ct);
        return waiting.Join(products, w => w.ProductId, p => p.Id, (w, p) => new StockAlertDemandDto(p.Id, p.Name, p.Sku, w.N, stock.GetValueOrDefault(p.Id)))
            .OrderByDescending(d => d.Waiting).ThenBy(d => d.Name, StringComparer.Ordinal).ToList();
    }

    public async Task<PagedResult<StockAlertDto>> ListAsync(Guid? productId, int? page, int? pageSize, CancellationToken ct = default)
    {
        var (p, size) = Paging.Normalize(page, pageSize);
        var query = db.Set<StockAlertSubscription>().AsNoTracking().Where(s => productId == null || s.ProductId == productId);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(s => s.CreatedUtc).ThenBy(s => s.Id).Skip((p - 1) * size).Take(size)
            .Select(s => new StockAlertDto(s.Id, s.ProductId, s.Email, s.CustomerId, s.CreatedUtc, s.NotifiedUtc)).ToListAsync(ct);
        return new PagedResult<StockAlertDto>(items, p, size, total);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) => await db.Set<StockAlertSubscription>().Where(s => s.Id == id).ExecuteDeleteAsync(ct) > 0;
}
