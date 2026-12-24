using System.Text.Json;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Audit;

internal sealed class AuditTrail(PiranhaCommerceDbContext db, AuditActor actor) : IAuditTrail
{
    public async Task RecordUpdateAsync(string entityType, string entityId, string? label, IReadOnlyList<AuditChange> changes, CancellationToken ct = default)
    {
        if (changes.Count == 0) return;
        db.Set<AuditEntry>().Add(new AuditEntry
        {
            WhenUtc = DateTimeOffset.UtcNow, Actor = actor.Name, Action = AuditAction.Updated, EntityType = entityType, EntityId = entityId, Label = label,
            Changes = JsonSerializer.Serialize(changes),
        });
        await db.SaveChangesAsync(ct);
    }
}
