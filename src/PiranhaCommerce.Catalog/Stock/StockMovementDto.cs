namespace PiranhaCommerce.Catalog;

public sealed record StockMovementDto(
    Guid Id, Guid ProductId, Guid LocationId, decimal Delta, decimal? Balance, string Reason, string? Reference, string? Actor, DateTimeOffset CreatedUtc);
