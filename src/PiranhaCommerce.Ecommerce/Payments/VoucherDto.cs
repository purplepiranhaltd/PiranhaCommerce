namespace PiranhaCommerce.Ecommerce;

public sealed record VoucherDto(
    Guid Id, string CodeLast4, decimal InitialValue, decimal Balance, string Currency, DateTimeOffset? ExpiresUtc, bool Active, string? Note, DateTimeOffset CreatedUtc);
