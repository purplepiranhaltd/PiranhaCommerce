namespace PiranhaCommerce.Customers;

public sealed record CustomerGroupDto(Guid Id, string Name, string? Description, int MemberCount, DateTimeOffset CreatedUtc, decimal DiscountPercent = 0m);
