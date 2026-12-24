namespace PiranhaCommerce.Ecommerce;

/// <param name="CategoryId">Null for products that are in no category.</param>
public sealed record CategorySalesDto(Guid? CategoryId, string Path, int Products, int Quantity, decimal Revenue);
