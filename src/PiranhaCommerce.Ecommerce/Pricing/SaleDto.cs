namespace PiranhaCommerce.Ecommerce;

public sealed record SaleDto(
    Guid Id, string Name, DateTimeOffset StartsUtc, DateTimeOffset EndsUtc, bool Enabled, decimal Percent, bool AllProducts, SaleStatus Status,
    IReadOnlyList<SaleProductDto> Products, IReadOnlyList<SaleCategoryDto> Categories);
