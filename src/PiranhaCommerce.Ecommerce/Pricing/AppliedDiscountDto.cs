namespace PiranhaCommerce.Ecommerce;

public sealed record AppliedDiscountDto(string Name, string? Code, decimal Amount, bool FreeShipping);
