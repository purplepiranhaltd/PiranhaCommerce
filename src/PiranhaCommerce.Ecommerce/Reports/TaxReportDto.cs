namespace PiranhaCommerce.Ecommerce;

public sealed record TaxReportDto(string Currency, DateOnly From, DateOnly To, IReadOnlyList<TaxRowDto> Rows, decimal TaxableTotal, decimal TaxTotal);
