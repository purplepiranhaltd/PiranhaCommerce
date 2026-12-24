namespace PiranhaCommerce.Customers;

/// <summary>Who a request is about. Contributors match their own records by <see cref="CustomerId"/> and, where they keep guest records, by <see cref="Email"/>.</summary>
public sealed record CustomerSubject(Guid CustomerId, string Email);
