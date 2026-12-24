namespace PiranhaCommerce.Ecommerce;

public sealed record CategorySalesReportDto(string Currency, DateOnly From, DateOnly To, IReadOnlyList<CategorySalesDto> Rows);
