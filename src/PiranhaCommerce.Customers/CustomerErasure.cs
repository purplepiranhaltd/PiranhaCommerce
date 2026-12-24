using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Customers;

/// <summary>
/// Proof that a customer's personal data was erased, kept so a request can be shown to have been honoured. It holds NO personal data:
/// the customer's old id (a random GUID that no longer points at anything), when, by whom (staff), and how many records each part changed.
/// </summary>
public class CustomerErasure : Entity
{
    public Guid CustomerId { get; set; }
    public DateTimeOffset ErasedUtc { get; set; }
    public string? Actor { get; set; }
    /// <summary>For example "orders: 3, baskets: 1". Counts only.</summary>
    public string? Details { get; set; }
}
