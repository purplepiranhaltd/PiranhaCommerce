namespace PiranhaCommerce.Core.Audit;

/// <param name="From">Null when created, or when the property is private.</param>
/// <param name="To">Null when deleted or cleared, or when the property is private.</param>
/// <param name="Hidden">True when the value is private: only the fact that it changed is recorded.</param>
public sealed record AuditChange(string Property, string? From, string? To, bool Hidden = false);
