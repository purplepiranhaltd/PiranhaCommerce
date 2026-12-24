namespace PiranhaCommerce.Ecommerce;

/// <param name="WeightGrams">One item's weight; null when the product has none set.</param>
public sealed record ShippingParcelLine(Guid ProductId, int Quantity, int? WeightGrams);
