namespace PiranhaCommerce.Ecommerce;

public sealed record SalesReportDto(string Currency, DateOnly From, DateOnly To, ReportInterval Interval, IReadOnlyList<SalesBucketDto> Buckets, SalesBucketDto Totals);
