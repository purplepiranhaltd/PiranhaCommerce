namespace PiranhaCommerce.Customers;

public sealed record AddressDto(
    Guid Id, Guid CustomerId, string? Label, string? Recipient, string Line1, string? Line2, string City,
    string? Region, string? PostalCode, string CountryCode);
