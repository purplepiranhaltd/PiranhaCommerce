namespace PiranhaCommerce.Catalog;

public sealed record VariantValueDto(Guid OptionId, string Option, Guid ValueId, string Value);
