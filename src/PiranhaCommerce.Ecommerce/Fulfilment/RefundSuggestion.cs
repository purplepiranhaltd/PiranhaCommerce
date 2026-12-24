namespace PiranhaCommerce.Ecommerce;

public static class RefundSuggestion
{
    /// <summary>
    /// What the buyer paid for the whole line: its price, less its share of any discount, plus its tax. Returned quantities are
    /// worked out from the CUMULATIVE share, so returning one of three in three separate returns refunds the line exactly, with no
    /// penny lost or gained to rounding.
    /// </summary>
    public static decimal ForLine(decimal lineTotal, decimal discount, decimal tax, int ordered, int alreadyReturned, int returningNow)
    {
        if (ordered <= 0 || returningNow <= 0) return 0m;
        var net = lineTotal - discount + tax;
        decimal Share(int n) => decimal.Round(net * n / ordered, 2, MidpointRounding.AwayFromZero);
        return Share(alreadyReturned + returningNow) - Share(alreadyReturned);
    }
}
