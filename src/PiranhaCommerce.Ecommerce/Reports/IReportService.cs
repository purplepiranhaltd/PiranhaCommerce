namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Reports over placed orders. Every report counts orders that were not cancelled, by the day they were placed (UTC), for an inclusive range of dates
/// (the last 30 days when none is given). Amounts are in the store's currency.
/// </summary>
public interface IReportService
{
    Task<SalesReportDto> SalesAsync(DateOnly? from, DateOnly? to, ReportInterval interval, CancellationToken ct = default);

    /// <param name="rollUpVariants">Count a variant's sales under its parent product.</param>
    Task<ProductSalesReportDto> ProductsAsync(DateOnly? from, DateOnly? to, ProductReportSort sort, int top, bool rollUpVariants, CancellationToken ct = default);

    /// <summary>A product in several categories counts in each, so the rows can add up to more than the total. A variant counts in its parent's categories.</summary>
    Task<CategorySalesReportDto> CategoriesAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default);

    Task<CustomerReportDto> CustomersAsync(DateOnly? from, DateOnly? to, int top, CancellationToken ct = default);

    /// <summary>Tax charged, by rate, before any refund. For the lines and for delivery.</summary>
    Task<TaxReportDto> TaxAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default);
}
