namespace PiranhaCommerce.Customers;

public sealed record CustomerGroupMemberDto(Guid CustomerId, string Email, string? FirstName, string? LastName, DateTimeOffset AddedUtc, string? AddedBy);
