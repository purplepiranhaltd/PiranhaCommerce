using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Customers;

/// <summary>
/// One thing staff did about a customer's sign-in (unlock, sign out, reset link, remove, switch off or on). Holds no password or token,
/// and goes when the customer is erased (it is part of their data, so it is in their export too).
/// </summary>
public class CustomerSignInEvent : Entity
{
    public Guid CustomerId { get; set; }
    public DateTimeOffset OccurredUtc { get; set; }
    /// <summary>Who did it: the staff member's email, or null when unknown.</summary>
    public string? Actor { get; set; }
    /// <summary>For example "unlocked", "signed-out", "reset-link", "sign-in-removed", "switched-off", "switched-on".</summary>
    public string Action { get; set; } = "";
    /// <summary>Short outcome where there is one, for example "Sent" or "RateLimited".</summary>
    public string? Detail { get; set; }
}
