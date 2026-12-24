using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Audit;

public sealed record AuditEntryDto(Guid Id, DateTimeOffset WhenUtc, string? Actor, AuditAction Action, string EntityType, string EntityId, string? Label, IReadOnlyList<AuditChange> Changes);
