using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Audit;

/// <summary>One recorded change. Written in the same transaction as the change itself, so it exists exactly when the change does.</summary>
public class AuditEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset WhenUtc { get; set; }
    /// <summary>The signed-in user's email (staff), "shopper" or "shopper:{id}" (storefront), or null when nobody was signed in (background work).</summary>
    public string? Actor { get; set; }
    public AuditAction Action { get; set; }
    /// <summary>The entity's class name, for example "Product".</summary>
    public required string EntityType { get; set; }
    /// <summary>The primary key, several values joined with "/".</summary>
    public required string EntityId { get; set; }
    /// <summary>A name to recognise it by (name, SKU, code or number), when it has one.</summary>
    public string? Label { get; set; }
    /// <summary>JSON list of <see cref="AuditChange"/>. Values of properties marked as private are never kept.</summary>
    public required string Changes { get; set; }
}
