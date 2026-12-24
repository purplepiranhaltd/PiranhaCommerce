using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Customers;

/// <summary>A postal address in a customer's address book. Orders copy the address they use, so editing this never changes history.</summary>
[Audited]
public class CustomerAddress : Entity
{
    public Guid CustomerId { get; set; }
    [AuditMask] public string? Label { get; set; }
    [AuditMask] public string? Recipient { get; set; }
    [AuditMask] public required string Line1 { get; set; }
    [AuditMask] public string? Line2 { get; set; }
    [AuditMask] public required string City { get; set; }
    [AuditMask] public string? Region { get; set; }
    [AuditMask] public string? PostalCode { get; set; }

    /// <summary>ISO 3166-1 alpha-2, upper-case (for example <c>GB</c>).</summary>
    [AuditMask] public required string CountryCode { get; set; }
}
