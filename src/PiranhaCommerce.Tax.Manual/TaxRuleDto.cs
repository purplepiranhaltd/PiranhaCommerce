namespace PiranhaCommerce.Tax.Manual;

public sealed record TaxRuleDto(Guid Id, string CountryCode, string Name, decimal Rate, Guid TaxClassId, string? TaxClassName);
