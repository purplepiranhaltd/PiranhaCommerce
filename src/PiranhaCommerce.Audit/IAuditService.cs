using PiranhaCommerce.Core.Paging;

namespace PiranhaCommerce.Audit;

public interface IAuditService
{
    /// <summary>Newest first. Every filter is optional: the entity type (class name) and id, the actor (exact), and an inclusive range of dates (UTC).</summary>
    Task<PagedResult<AuditEntryDto>> ListAsync(int? page, int? pageSize, string? entityType, string? entityId, string? actor, DateOnly? from, DateOnly? to, CancellationToken ct = default);
}
