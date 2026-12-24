namespace PiranhaCommerce.Catalog;

public static class StockTransferNumbers
{
    public const long First = 1001;
    public static string Format(long number) => $"TRF-{number}";
}
