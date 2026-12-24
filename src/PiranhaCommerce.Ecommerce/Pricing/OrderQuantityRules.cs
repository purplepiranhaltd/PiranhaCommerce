namespace PiranhaCommerce.Ecommerce;

/// <summary>Minimum and maximum order quantities, set on the online listing. Checked when a line is set on a basket and again at checkout.</summary>
internal static class OrderQuantityRules
{
    public static string? Problem(string name, int quantity, int? min, int? max)
    {
        if (min is { } lo && quantity < lo) return $"\"{name}\" must be ordered in quantities of at least {lo}.";
        if (max is { } hi && quantity > hi) return $"\"{name}\" can be ordered in quantities of at most {hi}.";
        return null;
    }
}
