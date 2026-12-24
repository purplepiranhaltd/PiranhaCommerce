using PiranhaCommerce.Core.Paging;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// What a shopper sees of the catalogue: only categories that are switched on and products that are published, with the price this shopper pays
/// (sales, group prices, quantity breaks and tax, from the same calculation baskets and checkout use), whether each can be bought, pictures and review totals.
/// </summary>
public interface IShopCatalogueService
{
    /// <summary>The category tree: active categories only (a switched-off category hides its sub-categories), with the number of products on sale in each.</summary>
    Task<IReadOnlyList<ShopCategoryDto>> CategoriesAsync(CancellationToken ct = default);

    Task<PagedResult<ShopProductSummaryDto>> ListAsync(ShopProductQuery query, Guid? customerId, CancellationToken ct = default);

    /// <summary>Active brands that have products on sale, with how many, by display order then name.</summary>
    Task<IReadOnlyList<ShopBrandDto>> BrandsAsync(CancellationToken ct = default);

    /// <summary>Tags that have products on sale, with how many, by name. Tags are for browsing by link (<c>tag=slug</c>); they are not a filter facet.</summary>
    Task<IReadOnlyList<ShopTagDto>> TagsAsync(CancellationToken ct = default);

    /// <summary>
    /// The filters a shopper can still use on this listing, with how many products each would give. Each facet is counted with every other filter
    /// applied except its own, so choosing one value shows what the others would add (values within one facet are alternatives; facets narrow each other).
    /// A value is left out when it would give nothing and is not chosen.
    /// </summary>
    Task<IReadOnlyList<ShopFacetDto>> FacetsAsync(ShopProductQuery query, CancellationToken ct = default);

    /// <summary>Null when there is no such product or it is not on sale. A variant's id gives its parent, with <c>SelectedVariantId</c> set.</summary>
    Task<ShopProductDto?> GetAsync(Guid productId, Guid? customerId, string? countryCode = null, CancellationToken ct = default);

    Task<ShopProductDto?> GetBySlugAsync(string slug, Guid? customerId, string? countryCode = null, CancellationToken ct = default);
}
