namespace PiranhaCommerce.Core.Audit;

/// <summary>
/// For the few changes made with set-based SQL (which the audit log cannot see on its own), a service says what it changed. Optional: when the Audit
/// package is not installed nothing is registered and the service skips it. Call it inside the same transaction as the change.
/// </summary>
public interface IAuditTrail
{
    Task RecordUpdateAsync(string entityType, string entityId, string? label, IReadOnlyList<AuditChange> changes, CancellationToken ct = default);
}
