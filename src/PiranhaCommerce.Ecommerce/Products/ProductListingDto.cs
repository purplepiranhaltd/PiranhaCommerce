namespace PiranhaCommerce.Ecommerce;

public sealed record ProductListingDto(Guid ProductId, bool Published, Guid? TaxClassId = null, int? WeightGrams = null, int? MinOrderQuantity = null, int? MaxOrderQuantity = null);
