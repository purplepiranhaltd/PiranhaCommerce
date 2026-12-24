namespace PiranhaCommerce.Ecommerce;

public sealed record VoucherEntryDto(Guid Id, decimal Amount, string Kind, Guid? OrderId, string? Reference, string? Actor, DateTimeOffset CreatedUtc);
