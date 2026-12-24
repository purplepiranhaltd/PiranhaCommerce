namespace PiranhaCommerce.Catalog;

/// <summary>Lets another package react to variants being made (the online store copies the parent's listing onto them).</summary>
public interface IVariantCreatedHandler
{
    Task OnCreatedAsync(Guid parentProductId, IReadOnlyCollection<Guid> variantProductIds, CancellationToken ct = default);
}
