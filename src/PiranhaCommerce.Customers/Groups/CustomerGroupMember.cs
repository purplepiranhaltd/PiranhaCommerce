using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Customers;

[Audited]
public class CustomerGroupMember : Entity
{
    public Guid GroupId { get; set; }
    public Guid CustomerId { get; set; }
    public DateTimeOffset AddedUtc { get; set; }
    public string? AddedBy { get; set; }
}
