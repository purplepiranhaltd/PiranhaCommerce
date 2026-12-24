namespace PiranhaCommerce.Ecommerce;

internal sealed record AppliedRule(Guid RuleId, string Name, string? Code, decimal Amount, bool FreeShipping);
