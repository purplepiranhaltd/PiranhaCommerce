using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class UnreconciledPaymentService(PiranhaCommerceDbContext db, IPaymentService payments) : IUnreconciledPaymentService
{
    public async Task<PagedResult<UnreconciledPaymentDto>> ListAsync(int? page, int? pageSize, bool? resolved, CancellationToken ct = default)
    {
        var (p, size) = Paging.Normalize(page, pageSize);
        var query = db.Set<UnreconciledPayment>().AsNoTracking().AsQueryable();
        if (resolved is { } r) query = r ? query.Where(u => u.ResolvedUtc != null) : query.Where(u => u.ResolvedUtc == null);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(u => u.CreatedUtc).ThenBy(u => u.Id).Skip((p - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<UnreconciledPaymentDto>(await ToDtosAsync(rows, ct), p, size, total);
    }

    public Task<int> OpenCountAsync(CancellationToken ct = default) =>
        db.Set<UnreconciledPayment>().AsNoTracking().CountAsync(u => u.ResolvedUtc == null, ct);

    public async Task<UnreconciledPaymentDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var row = await db.Set<UnreconciledPayment>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        return row is null ? null : (await ToDtosAsync([row], ct))[0];
    }

    public async Task<UnreconciledPaymentDto?> ResolveAsync(Guid id, ResolveUnreconciledInput input, string? actor = null, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (string.IsNullOrWhiteSpace(input.Resolution)) throw new PiranhaCommerceValidationException(nameof(input.Resolution), "Say what was done about it.");
        var note = input.Resolution.Trim();
        var now = DateTimeOffset.UtcNow;

        // Conditional: two people resolving the same item cannot both succeed, and the second hears about it.
        var changed = await db.Set<UnreconciledPayment>().Where(u => u.Id == id && u.ResolvedUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.ResolvedUtc, (DateTimeOffset?)now).SetProperty(u => u.ResolvedBy, actor).SetProperty(u => u.Resolution, note), ct);
        if (changed == 0)
        {
            if (!await db.Set<UnreconciledPayment>().AnyAsync(u => u.Id == id, ct)) return null;
            throw new PiranhaCommerceConflictException("That has already been resolved.");
        }
        return await GetAsync(id, ct);
    }

    public async Task<UnreconciledPaymentDto?> RetryAsync(Guid id, string? actor = null, CancellationToken ct = default)
    {
        var row = await db.Set<UnreconciledPayment>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (row is null) return null;
        if (row.ResolvedUtc is not null) throw new PiranhaCommerceConflictException("That has already been resolved.");

        var e = new GatewayEvent(row.Kind, row.OrderId, row.Amount, row.Currency, row.Reference);
        try
        {
            await GatewayBooking.BookAsync(db, payments, row.Provider, $"Confirmed by {row.Provider} (booked on retry)", actor ?? $"gateway:{row.Provider}", e, ct);
        }
        catch (Exception ex) when (ex is PiranhaCommerceConflictException or PiranhaCommerceValidationException)
        {
            // Booked by someone else in the meantime (the same reference exists): that is a resolution, not a failure.
            if (!await db.Set<Payment>().AsNoTracking().AnyAsync(p => p.Provider == row.Provider && p.Reference == row.Reference, ct))
            {
                db.ChangeTracker.Clear();
                var reason = Truncate(ex.Message, 500);
                await db.Set<UnreconciledPayment>().Where(u => u.Id == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.Reason, reason), ct);
                throw new PiranhaCommerceConflictException($"Still cannot be booked: {ex.Message}");
            }
        }

        var now = DateTimeOffset.UtcNow;
        await db.Set<UnreconciledPayment>().Where(u => u.Id == id && u.ResolvedUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.ResolvedUtc, (DateTimeOffset?)now).SetProperty(u => u.ResolvedBy, actor)
                .SetProperty(u => u.Resolution, "Booked against the order."), ct);
        return await GetAsync(id, ct);
    }

    private async Task<IReadOnlyList<UnreconciledPaymentDto>> ToDtosAsync(IReadOnlyList<UnreconciledPayment> rows, CancellationToken ct)
    {
        var ids = rows.Select(r => r.OrderId).Distinct().ToList();
        var numbers = await db.Set<Order>().AsNoTracking().Where(o => ids.Contains(o.Id)).Select(o => new { o.Id, o.Number }).ToListAsync(ct);
        var byId = numbers.ToDictionary(n => n.Id, n => OrderNumbers.Format(n.Number));
        return rows.Select(r => new UnreconciledPaymentDto(r.Id, r.Provider, r.Kind, r.OrderId, byId.GetValueOrDefault(r.OrderId), r.Amount, r.Currency,
            r.Reference, r.Reason, r.CreatedUtc, r.ResolvedUtc, r.ResolvedBy, r.Resolution)).ToList();
    }

    internal static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}
