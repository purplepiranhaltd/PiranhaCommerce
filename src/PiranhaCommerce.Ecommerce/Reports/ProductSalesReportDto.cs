namespace PiranhaCommerce.Ecommerce;

public sealed record ProductSalesReportDto(string Currency, DateOnly From, DateOnly To, ProductReportSort Sort, bool RolledUp, IReadOnlyList<ProductSalesDto> Rows);
