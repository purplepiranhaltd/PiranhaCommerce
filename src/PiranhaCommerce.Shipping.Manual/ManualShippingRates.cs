namespace PiranhaCommerce.Shipping.Manual;

/// <summary>The pricing rules, kept apart from the database so they are easy to read and test.</summary>
public static class ManualShippingRates
{
    public const string Fallback = "*";

    /// <summary>
    /// The price for a destination, weight and basket value, or null when no row covers them (the method is then not offered).
    /// A method priced by zone serves only the zones it has rows for. A method priced by country uses the rows for the destination
    /// country when there are any, else the <c>*</c> rows. Within those, the row whose weight band and value band both hold the parcel.
    /// </summary>
    public static decimal? PriceFor(IReadOnlyList<ManualShippingRate> rates, string countryCode, long weightGrams, decimal goodsValue, Guid? zoneId = null)
    {
        IEnumerable<ManualShippingRate> pool;
        if (rates.Any(r => r.ZoneId is not null))
            pool = zoneId is null ? [] : rates.Where(r => r.ZoneId == zoneId);
        else
        {
            var exact = rates.Where(r => string.Equals(r.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase)).ToList();
            pool = exact.Count > 0 ? exact : rates.Where(r => r.CountryCode == Fallback);
        }
        var row = pool.OrderBy(r => r.MinWeightGrams).ThenBy(r => r.MinGoodsValue).FirstOrDefault(r =>
            weightGrams >= r.MinWeightGrams && (r.MaxWeightGrams is null || weightGrams < r.MaxWeightGrams)
            && goodsValue >= r.MinGoodsValue && (r.MaxGoodsValue is null || goodsValue < r.MaxGoodsValue));
        return row is null ? null : Charge(row, weightGrams, goodsValue);
    }

    /// <summary>What one row charges, rounded to the penny the way the order's other figures are.</summary>
    public static decimal Charge(ManualShippingRate row, long weightGrams, decimal goodsValue)
    {
        var overKg = Math.Max(0, weightGrams - row.MinWeightGrams) / 1000m;
        return Math.Round(row.Price + goodsValue * row.PercentOfGoods / 100m + overKg * row.PerKg, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The first problem with a set of rows, or null: a band must end after it starts, a method uses countries or zones, and two rows for the
    /// same destination may not both cover one parcel (their weight bands and their value bands both overlap).
    /// </summary>
    public static string? Problem(IReadOnlyList<ManualShippingRateInput> rates)
    {
        foreach (var r in rates)
        {
            if (r.MaxWeightGrams is { } max && max <= r.MinWeightGrams) return "A weight band must end above where it starts.";
            if (r.MaxGoodsValue is { } top && top <= r.MinGoodsValue) return "A basket value band must end above where it starts.";
        }
        if (rates.Any(r => r.ZoneId is not null) && rates.Any(r => r.ZoneId is null))
            return "A method sets its rates by country or by zone, not both.";
        static bool Overlap(decimal aFrom, decimal? aTo, decimal bFrom, decimal? bTo) => (aTo is null || bFrom < aTo) && (bTo is null || aFrom < bTo);
        foreach (var group in rates.GroupBy(r => r.ZoneId?.ToString() ?? (r.CountryCode ?? "").ToUpperInvariant()))
        {
            var list = group.ToList();
            for (var i = 0; i < list.Count; i++)
                for (var j = i + 1; j < list.Count; j++)
                    if (Overlap(list[i].MinWeightGrams, list[i].MaxWeightGrams, list[j].MinWeightGrams, list[j].MaxWeightGrams)
                        && Overlap(list[i].MinGoodsValue, list[i].MaxGoodsValue, list[j].MinGoodsValue, list[j].MaxGoodsValue))
                        return $"Two rates for {(group.First().ZoneId is null ? group.Key : "one zone")} cover the same weight and basket value.";
        }
        return null;
    }
}
