namespace PiranhaCommerce.Catalog;

public static class StockLocations
{
    /// <summary>Id of the location created by the framework, used whenever a caller does not name one.</summary>
    public static readonly Guid DefaultId = new("00000000-0000-0000-0000-000000000001");
    public const string DefaultCode = "MAIN";
}
