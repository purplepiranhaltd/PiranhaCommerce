namespace PiranhaCommerce.Ecommerce;

/// <summary>A location that supplies online orders. A lower <see cref="Rank"/> is preferred.</summary>
public class SupplyLocation
{
    public Guid LocationId { get; set; }
    public int Rank { get; set; }
}
