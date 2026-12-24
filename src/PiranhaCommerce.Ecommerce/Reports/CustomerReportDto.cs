namespace PiranhaCommerce.Ecommerce;

public sealed record CustomerReportDto(string Currency, DateOnly From, DateOnly To, int NewCustomers, int GuestOrders, decimal GuestTotal, IReadOnlyList<CustomerSpendDto> Top);
