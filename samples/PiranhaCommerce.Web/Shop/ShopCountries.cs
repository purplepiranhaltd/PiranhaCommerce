namespace PiranhaCommerce.Web.Shop;

public static class ShopCountries
{
    public static readonly IReadOnlyList<(string Code, string Name)> All =
        [("GB", "United Kingdom"), ("IE", "Ireland"), ("FR", "France"), ("DE", "Germany"), ("US", "United States")];

    public static string NameOf(string code) => All.FirstOrDefault(c => c.Code.Equals(code, StringComparison.OrdinalIgnoreCase)).Name ?? code.ToUpperInvariant();
}
