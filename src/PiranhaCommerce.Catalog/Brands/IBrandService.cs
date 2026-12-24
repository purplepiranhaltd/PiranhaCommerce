using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog;

public interface IBrandService
{
    /// <summary>Every brand, with how many products carry it; by display order, then name.</summary>
    Task<IReadOnlyList<BrandDto>> ListAsync(CancellationToken ct = default);
    Task<BrandDto?> GetAsync(Guid id, CancellationToken ct = default);
    Task<BrandDto?> GetBySlugAsync(string slug, CancellationToken ct = default);
    [RequiresPermission(Permissions.CatalogEdit)]
    Task<BrandDto> CreateAsync(BrandInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.CatalogEdit)]
    Task<BrandDto?> UpdateAsync(Guid id, BrandInput input, CancellationToken ct = default);

    /// <summary>False when not found. Throws <see cref="PiranhaCommerceConflictException"/> while products still carry the brand.</summary>
    [RequiresPermission(Permissions.CatalogEdit)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>Null when the product does not exist. For a variant, its parent's brand.</summary>
    Task<ProductBrandDto?> GetProductBrandAsync(Guid productId, CancellationToken ct = default);

    /// <summary>Null when the product does not exist. A validation error for an unknown brand, or for a variant (set it on the parent).</summary>
    [RequiresPermission(Permissions.CatalogEdit)]
    Task<ProductBrandDto?> SetProductBrandAsync(Guid productId, Guid? brandId, CancellationToken ct = default);

    /// <summary>The brand with this name (any letter case), or null.</summary>
    Task<Guid?> FindIdByNameAsync(string name, CancellationToken ct = default);

    /// <summary>The brand with this name, made when there is none. Used by the catalogue import.</summary>
    Task<Guid> GetOrCreateByNameAsync(string name, CancellationToken ct = default);

    /// <summary>The names of the brands the given products carry (a variant shows its parent's), by product id. Products with none are left out.</summary>
    Task<IReadOnlyDictionary<Guid, string>> NamesForProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken ct = default);
}
