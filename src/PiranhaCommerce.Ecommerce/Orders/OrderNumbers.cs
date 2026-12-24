namespace PiranhaCommerce.Ecommerce;

public static class OrderNumbers
{
    public const long First = 1001;
    public static string Format(long number) => $"ORD-{number}";
}
