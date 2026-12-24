namespace PiranhaCommerce.Customers;

/// <summary>What a shopper may see of their own record: never the staff-only notes.</summary>
public sealed record ProfileDto(Guid Id, string Email, string? FirstName, string? LastName, string? Phone);
