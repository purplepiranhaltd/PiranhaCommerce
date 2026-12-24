namespace PiranhaCommerce.Catalog;

public sealed class StockOptions
{
    public const string SectionName = "PiranhaCommerce:Stock";

    /// <summary>
    /// Sending and receiving a transfer are two people's jobs. Set this to let one user do both, for a shop with a single member of staff.
    /// </summary>
    public bool AllowSameUserToReceive { get; set; }
}
