namespace PiranhaCommerce.Catalog;

/// <summary>One line of a batch stock change made inside a caller's transaction (see <see cref="IStockService.ApplyInTransactionAsync"/>).</summary>
public sealed record StockChange(Guid ProductId, decimal Delta, string Reason, string? Reference, string? Label = null, Guid? LocationId = null);
