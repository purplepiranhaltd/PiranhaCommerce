namespace PiranhaCommerce.Ecommerce;

public sealed record CustomerSpendDto(Guid CustomerId, string Email, string? Name, int Orders, decimal Total, DateTimeOffset LastOrderUtc);
