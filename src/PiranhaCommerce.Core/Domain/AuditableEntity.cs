namespace PiranhaCommerce.Core.Domain;

/// <summary>Entity that tracks creation and modification time (UTC).</summary>
public abstract class AuditableEntity : Entity
{
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? UpdatedUtc { get; set; }
}
