namespace PiranhaCommerce.Catalog;

public sealed record StockAdjustmentResult(StockMovementDto Movement, decimal Quantity);
