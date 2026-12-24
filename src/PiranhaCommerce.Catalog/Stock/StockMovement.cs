using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

/// <summary>Append-only audit ledger of every change to a product's stock. Never updated or deleted by the framework.</summary>
public class StockMovement : Entity
{
    public Guid ProductId { get; set; }
    public Guid LocationId { get; set; }
    public decimal Delta { get; set; }

    /// <summary>Quantity at this location immediately after the movement; null for movements recorded before balances were kept.</summary>
    public decimal? Balance { get; set; }
    public required string Reason { get; set; }
    public string? Reference { get; set; }
    public string? Actor { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
