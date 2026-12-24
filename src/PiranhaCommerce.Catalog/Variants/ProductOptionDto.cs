namespace PiranhaCommerce.Catalog;

public sealed record ProductOptionDto(Guid Id, string Name, IReadOnlyList<OptionValueDto> Values);
