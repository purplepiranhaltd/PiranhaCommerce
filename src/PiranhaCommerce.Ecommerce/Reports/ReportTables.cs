using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

public static class ReportTables
{
    private static string M(decimal v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    private static string D(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string N(decimal v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    public static ReportTable Of(SalesReportDto r)
    {
        var label = r.Interval switch { ReportInterval.Month => "Month starting", ReportInterval.Week => "Week starting", _ => "Day" };
        return new($"Sales by {r.Interval.ToString().ToLowerInvariant()}, {D(r.From)} to {D(r.To)} ({r.Currency})",
            [label, "Orders", "Units", "Goods", "Discounts", "Shipping", "Tax", "Total", "Refunded", "Net"],
            [.. r.Buckets.Select(Row), [.. Row(r.Totals with { Period = r.From }).Select((c, i) => i == 0 ? "Total" : c)]]);
        static IReadOnlyList<string> Row(SalesBucketDto b) => [D(b.Period), b.Orders.ToString(CultureInfo.InvariantCulture), b.Units.ToString(CultureInfo.InvariantCulture), M(b.Goods), M(b.Discounts), M(b.Shipping), M(b.Tax), M(b.Total), M(b.Refunded), M(b.Net)];
    }

    public static ReportTable Of(ProductSalesReportDto r) => new($"Best sellers by {r.Sort.ToString().ToLowerInvariant()}, {D(r.From)} to {D(r.To)} ({r.Currency}){(r.RolledUp ? ", variants under their parent" : "")}",
        ["Product", "SKU", "Orders", "Quantity", "Revenue", "Returned"],
        [.. r.Rows.Select(p => (IReadOnlyList<string>)[p.Name, p.Sku ?? "", p.Orders.ToString(CultureInfo.InvariantCulture), p.Quantity.ToString(CultureInfo.InvariantCulture), M(p.Revenue), p.Returned.ToString(CultureInfo.InvariantCulture)])]);

    public static ReportTable Of(CategorySalesReportDto r) => new($"Sales by category, {D(r.From)} to {D(r.To)} ({r.Currency})",
        ["Category", "Products", "Quantity", "Revenue"],
        [.. r.Rows.Select(c => (IReadOnlyList<string>)[c.Path, c.Products.ToString(CultureInfo.InvariantCulture), c.Quantity.ToString(CultureInfo.InvariantCulture), M(c.Revenue)])]);

    public static ReportTable Of(CustomerReportDto r) => new($"Top customers, {D(r.From)} to {D(r.To)} ({r.Currency}); {r.NewCustomers} new customers; {r.GuestOrders} guest orders worth {M(r.GuestTotal)}",
        ["Customer", "Email", "Orders", "Total", "Last order"],
        [.. r.Top.Select(c => (IReadOnlyList<string>)[c.Name ?? "", c.Email, c.Orders.ToString(CultureInfo.InvariantCulture), M(c.Total), c.LastOrderUtc.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)])]);

    public static ReportTable Of(TaxReportDto r) => new($"Tax charged, {D(r.From)} to {D(r.To)} ({r.Currency}), before refunds",
        ["Tax", "Rate %", "On", "Taxable", "Tax"],
        [.. r.Rows.Select(t => (IReadOnlyList<string>)[t.Name, N(t.Rate), t.Shipping ? "Delivery" : "Goods", M(t.Taxable), M(t.Tax)]), ["Total", "", "", M(r.TaxableTotal), M(r.TaxTotal)]]);
}
