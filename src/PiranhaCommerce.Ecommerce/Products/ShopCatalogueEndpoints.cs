using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ShopCatalogueEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        // Open to everyone. A shopper who sends their token also sees their own prices (groups); anyone else sees sale and regular prices.
        storefront.MapGet("/categories", async (IShopCatalogueService svc, CancellationToken ct) => Results.Ok(await svc.CategoriesAsync(ct))).AllowAnonymous().WithTags("Storefront catalogue");

        storefront.MapGet("/products", async (Guid? categoryId, string? category, string? q, ShopSort? sort, decimal? minPrice, decimal? maxPrice, bool? inStock, string[]? brand, string[]? spec, string[]? tag, int? page, int? pageSize, string? countryCode,
                ClaimsPrincipal user, IShopCatalogueService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(new ShopProductQuery
            {
                CategoryId = categoryId, CategorySlug = category, Search = q, Sort = sort ?? ShopSort.Name, MinPrice = minPrice, MaxPrice = maxPrice,
                InStockOnly = inStock == true, Brands = [.. brand ?? []], Specs = [.. spec ?? []], Tags = [.. tag ?? []], Page = page, PageSize = pageSize, CountryCode = countryCode,
            }, user.CustomerId(), ct))).AllowAnonymous().WithTags("Storefront catalogue");

        // The filters left for a listing, with counts. Takes the same query values as /products.
        storefront.MapGet("/products/facets", async (Guid? categoryId, string? category, string? q, decimal? minPrice, decimal? maxPrice, bool? inStock, string[]? brand, string[]? spec, string[]? tag,
                IShopCatalogueService svc, CancellationToken ct) =>
            Results.Ok(await svc.FacetsAsync(new ShopProductQuery
            {
                CategoryId = categoryId, CategorySlug = category, Search = q, MinPrice = minPrice, MaxPrice = maxPrice, InStockOnly = inStock == true, Brands = [.. brand ?? []], Specs = [.. spec ?? []], Tags = [.. tag ?? []],
            }, ct))).AllowAnonymous().WithTags("Storefront catalogue");

        storefront.MapGet("/tags", async (IShopCatalogueService svc, CancellationToken ct) => Results.Ok(await svc.TagsAsync(ct))).AllowAnonymous().WithTags("Storefront catalogue");

        storefront.MapGet("/brands", async (IShopCatalogueService svc, CancellationToken ct) => Results.Ok(await svc.BrandsAsync(ct))).AllowAnonymous().WithTags("Storefront catalogue");

        storefront.MapGet("/products/{productId:guid}", async (Guid productId, string? countryCode, ClaimsPrincipal user, IShopCatalogueService svc, CancellationToken ct) =>
            await svc.GetAsync(productId, user.CustomerId(), countryCode, ct) is { } p ? Results.Ok(p) : Results.NotFound()).AllowAnonymous().WithTags("Storefront catalogue");

        storefront.MapGet("/products/by-slug/{slug}", async (string slug, string? countryCode, ClaimsPrincipal user, IShopCatalogueService svc, CancellationToken ct) =>
            await svc.GetBySlugAsync(slug, user.CustomerId(), countryCode, ct) is { } p ? Results.Ok(p) : Results.NotFound()).AllowAnonymous().WithTags("Storefront catalogue");
    }
}
