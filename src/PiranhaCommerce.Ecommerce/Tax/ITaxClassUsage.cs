namespace PiranhaCommerce.Ecommerce;

/// <summary>Something that refers to tax classes (a provider's rates, say), so a class it uses is not deleted.</summary>
public interface ITaxClassUsage
{
    Task<bool> IsUsedAsync(Guid taxClassId, CancellationToken ct = default);
}
