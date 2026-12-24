namespace PiranhaCommerce.Ecommerce;

/// <summary>One lifecycle, one field. Payment, shipment and refund will be their own records that move the stage.</summary>
public enum OrderStage { Placed = 0, Processing = 1, Completed = 2, Cancelled = 3 }
