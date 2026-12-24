namespace PiranhaCommerce.Ecommerce;

/// <param name="Revenue">The goods after any discount and before tax.</param>
/// <param name="Returned">Units on these lines that have since been returned.</param>
public sealed record ProductSalesDto(Guid ProductId, string Name, string? Sku, int Orders, int Quantity, decimal Revenue, int Returned);
