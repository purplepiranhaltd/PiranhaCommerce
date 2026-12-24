using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IProductListingService
{
    /// <summary>Null when the product does not exist; an unpublished listing when it exists but was never configured.</summary>
    Task<ProductListingDto?> GetAsync(Guid productId, CancellationToken ct = default);

    /// <summary>Creates or updates the listing. Null when the product does not exist.</summary>
    [RequiresPermission(Permissions.CatalogEdit)]
    Task<ProductListingDto?> SetAsync(Guid productId, ProductListingInput input, CancellationToken ct = default);
}
