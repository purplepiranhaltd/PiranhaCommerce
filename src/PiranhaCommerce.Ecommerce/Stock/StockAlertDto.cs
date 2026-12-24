namespace PiranhaCommerce.Ecommerce;

public sealed record StockAlertDto(Guid Id, Guid ProductId, string Email, Guid? CustomerId, DateTimeOffset CreatedUtc, DateTimeOffset? NotifiedUtc);
