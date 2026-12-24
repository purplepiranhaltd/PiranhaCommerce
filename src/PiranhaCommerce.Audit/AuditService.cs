using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Audit;

internal sealed class AuditService(PiranhaCommerceDbContext db) : IAuditService
{
    public async Task<PagedResult<AuditEntryDto>> ListAsync(int? page, int? pageSize, string? entityType, string? entityId, string? actor, DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        var (p, size) = Paging.Normalize(page, pageSize);
        if (from is { } f && to is { } t && f > t) throw new PiranhaCommerceValidationException("from", "The start date is after the end date.");
        var q = db.Set<AuditEntry>().AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(entityType)) { var type = entityType.Trim(); q = q.Where(e => e.EntityType == type); }
        if (!string.IsNullOrWhiteSpace(entityId)) { var id = entityId.Trim(); q = q.Where(e => e.EntityId == id); }
        if (!string.IsNullOrWhiteSpace(actor)) { var a = actor.Trim(); q = q.Where(e => e.Actor == a); }
        if (from is { } start) { var s = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero); q = q.Where(e => e.WhenUtc >= s); }
        if (to is { } end) { var after = new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero); q = q.Where(e => e.WhenUtc < after); }

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(e => e.WhenUtc).ThenByDescending(e => e.Id).Skip((p - 1) * size).Take(size).ToListAsync(ct);
        var items = rows.Select(e => new AuditEntryDto(e.Id, e.WhenUtc, e.Actor, e.Action, e.EntityType, e.EntityId, e.Label,
            JsonSerializer.Deserialize<List<AuditChange>>(e.Changes) ?? [])).ToList();
        return new PagedResult<AuditEntryDto>(items, p, size, total);
    }
}
