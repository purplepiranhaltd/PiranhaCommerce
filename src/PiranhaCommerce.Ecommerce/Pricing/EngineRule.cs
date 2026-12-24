namespace PiranhaCommerce.Ecommerce;

internal sealed record EngineRule(DiscountRule Rule, HashSet<Guid> Products, HashSet<Guid> Categories);
