using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Core.Identity;

/// <summary>
/// A key for another system to call the API. It is not a person: it is a service account with its own roles, so it can do exactly what those roles
/// allow and nothing else, and it shows in the audit log under its own name. Only a hash of the secret is stored.
/// </summary>
[Audited]
public class ApiKey
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>What the key is for, e.g. "Warehouse system".</summary>
    public string Name { get; set; } = "";

    /// <summary>The service-account user the key acts as. Its roles decide what the key may do.</summary>
    public Guid UserId { get; set; }

    /// <summary>The first part of the key, kept in the clear to find it and to let a person recognise it.</summary>
    public string Prefix { get; set; } = "";

    [AuditMask]
    public string SecretHash { get; set; } = "";

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiresUtc { get; set; }
    public DateTimeOffset? LastUsedUtc { get; set; }
    public DateTimeOffset? RevokedUtc { get; set; }
}
