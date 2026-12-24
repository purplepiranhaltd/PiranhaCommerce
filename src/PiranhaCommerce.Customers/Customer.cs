using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Customers;

/// <summary>
/// A person or business that buys, shared by every sales channel. Not an admin user: a customer may later be linked to a
/// storefront login, but holds no permissions of its own.
/// </summary>
[Audited]
public class Customer : AuditableEntity
{
    [AuditMask] public required string Email { get; set; }

    /// <summary>Canonical form (trimmed, upper-case) used for uniqueness and lookup, so the database guarantees one customer per email.</summary>
    [AuditMask] public required string NormalizedEmail { get; set; }

    [AuditMask] public string? FirstName { get; set; }
    [AuditMask] public string? LastName { get; set; }
    [AuditMask] public string? Phone { get; set; }

    /// <summary>Staff-only notes. Never shown to the customer.</summary>
    [AuditMask] public string? Notes { get; set; }

    public bool Active { get; set; } = true;
}
