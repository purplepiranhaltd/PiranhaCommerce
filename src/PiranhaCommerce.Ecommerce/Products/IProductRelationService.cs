using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IProductRelationService
{
    /// <summary>Null when the product does not exist.</summary>
    Task<ProductRelationsDto?> GetAsync(Guid productId, CancellationToken ct = default);

    /// <summary>
    /// Replaces the product's suggestions. Null when the product does not exist. Validation error for a product suggested for itself, one that does not exist,
    /// a variant (suggest the main product), or the same product twice in a list.
    /// </summary>
    [RequiresPermission(Permissions.CatalogEdit)]
    Task<ProductRelationsDto?> SetAsync(Guid productId, ProductRelationsInput input, CancellationToken ct = default);

    /// <summary>What to show shoppers on a product's page. Null when the product does not exist or is not on sale.</summary>
    Task<SuggestionsDto?> ForProductAsync(Guid productId, Guid? customerId = null, CancellationToken ct = default);

    /// <summary>
    /// Cross-sell suggestions for a basket: the cross-sell products of the given products that are on sale, leaving out anything already in the basket,
    /// those suggested by the most products first. At most 12.
    /// </summary>
    Task<IReadOnlyList<SuggestedProductDto>> CrossSellForBasketAsync(IReadOnlyCollection<Guid> productIds, Guid? customerId = null, CancellationToken ct = default);
}
