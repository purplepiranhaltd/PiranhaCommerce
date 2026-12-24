namespace PiranhaCommerce.Catalog;

/// <summary>The staff user making a stock change, read from their token (never from the request body).</summary>
public sealed record StockActor(Guid? UserId, string? Name);
