using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ProductRelationService(PiranhaCommerceDbContext db, IOptions<EcommerceOptions> options, IGroupPricingService pricing) : IProductRelationService
{
    public const int MaxPerKind = 20;
    public const int MaxBasketSuggestions = 12;

    /// <summary>The parent product a variant belongs to, else the product itself.</summary>
    private async Task<Guid> ParentAsync(Guid productId, CancellationToken ct) =>
        await db.Set<ProductVariant>().AsNoTracking().Where(v => v.ProductId == productId).Select(v => (Guid?)v.ParentProductId).FirstOrDefaultAsync(ct) ?? productId;

    public async Task<ProductRelationsDto?> GetAsync(Guid productId, CancellationToken ct = default)
    {
        if (!await db.Set<Product>().AnyAsync(p => p.Id == productId, ct)) return null;
        var rows = await db.Set<ProductRelation>().AsNoTracking().Where(r => r.ProductId == productId).OrderBy(r => r.SortOrder).ToListAsync(ct);
        var ids = rows.Select(r => r.RelatedProductId).ToList();
        var products = await db.Set<Product>().AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name, p.Sku, p.Price }).ToDictionaryAsync(p => p.Id, ct);
        var published = (await db.Set<ProductListing>().AsNoTracking().Where(l => ids.Contains(l.ProductId) && l.Published).Select(l => l.ProductId).ToListAsync(ct)).ToHashSet();
        List<ProductRelationDto> Of(ProductRelationKind kind) => rows.Where(r => r.Kind == kind && products.ContainsKey(r.RelatedProductId))
            .Select(r => { var p = products[r.RelatedProductId]; return new ProductRelationDto(p.Id, p.Name, p.Sku, p.Price, published.Contains(p.Id)); }).ToList();
        return new ProductRelationsDto(Of(ProductRelationKind.Related), Of(ProductRelationKind.CrossSell));
    }

    public async Task<ProductRelationsDto?> SetAsync(Guid productId, ProductRelationsInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (!await db.Set<Product>().AnyAsync(p => p.Id == productId, ct)) return null;
        if (await db.Set<ProductVariant>().AnyAsync(v => v.ProductId == productId, ct))
            throw new PiranhaCommerceValidationException("productId", "Suggestions belong to the main product, not to one of its variants.");

        foreach (var (name, list) in new[] { (nameof(input.Related), input.Related), (nameof(input.CrossSell), input.CrossSell) })
        {
            if (list.Distinct().Count() != list.Count) throw new PiranhaCommerceValidationException(name, "A product can be in a list once.");
            if (list.Contains(productId)) throw new PiranhaCommerceValidationException(name, "A product cannot be suggested for itself.");
        }
        var all = input.Related.Concat(input.CrossSell).Distinct().ToList();
        if (all.Count > 0)
        {
            if (await db.Set<Product>().CountAsync(p => all.Contains(p.Id), ct) != all.Count)
                throw new PiranhaCommerceValidationException(nameof(input.Related), "One of the products does not exist.");
            if (await db.Set<ProductVariant>().AnyAsync(v => all.Contains(v.ProductId), ct))
                throw new PiranhaCommerceValidationException(nameof(input.Related), "Suggest the main product, not one of its variants.");
        }

        var strategy = db.Database.CreateExecutionStrategy();
        var expected = input.Related.Count + input.CrossSell.Count;
        await strategy.ExecuteInTransactionAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                await db.Set<ProductRelation>().Where(r => r.ProductId == productId).ExecuteDeleteAsync(token);
                var order = 0;
                foreach (var id in input.Related) db.Add(new ProductRelation { ProductId = productId, RelatedProductId = id, Kind = ProductRelationKind.Related, SortOrder = order++ });
                order = 0;
                foreach (var id in input.CrossSell) db.Add(new ProductRelation { ProductId = productId, RelatedProductId = id, Kind = ProductRelationKind.CrossSell, SortOrder = order++ });
                await db.SaveChangesAsync(token);
                return true;
            },
            async token => await db.Set<ProductRelation>().AsNoTracking().CountAsync(r => r.ProductId == productId, token) == expected,
            ct);
        return await GetAsync(productId, ct);
    }

    public async Task<SuggestionsDto?> ForProductAsync(Guid productId, Guid? customerId = null, CancellationToken ct = default)
    {
        var id = await ParentAsync(productId, ct);
        if (!await db.Set<ProductListing>().AsNoTracking().AnyAsync(l => l.ProductId == id && l.Published, ct)) return null;
        var rows = await db.Set<ProductRelation>().AsNoTracking().Where(r => r.ProductId == id).OrderBy(r => r.SortOrder).ToListAsync(ct);
        var shown = await ShownAsync(rows.Select(r => r.RelatedProductId).Distinct().ToList(), customerId, ct);
        IReadOnlyList<SuggestedProductDto> Of(ProductRelationKind kind) => rows.Where(r => r.Kind == kind && shown.ContainsKey(r.RelatedProductId)).Select(r => shown[r.RelatedProductId]).ToList();
        return new SuggestionsDto(Of(ProductRelationKind.Related), Of(ProductRelationKind.CrossSell));
    }

    public async Task<IReadOnlyList<SuggestedProductDto>> CrossSellForBasketAsync(IReadOnlyCollection<Guid> productIds, Guid? customerId = null, CancellationToken ct = default)
    {
        if (productIds.Count == 0) return [];
        // A variant in the basket counts as its parent: that is where the suggestions are kept.
        var sources = new HashSet<Guid>(productIds);
        var variants = await db.Set<ProductVariant>().AsNoTracking().Where(v => productIds.Contains(v.ProductId)).Select(v => new { v.ProductId, v.ParentProductId }).ToListAsync(ct);
        foreach (var v in variants) sources.Add(v.ParentProductId);
        var inBasket = sources.Concat(productIds).ToHashSet();
        var sourceList = sources.ToList();

        var rows = await db.Set<ProductRelation>().AsNoTracking().Where(r => r.Kind == ProductRelationKind.CrossSell && sourceList.Contains(r.ProductId)).ToListAsync(ct);
        var wanted = rows.Where(r => !inBasket.Contains(r.RelatedProductId)).GroupBy(r => r.RelatedProductId)
            .Select(g => new { Id = g.Key, Votes = g.Select(r => r.ProductId).Distinct().Count(), Best = g.Min(r => r.SortOrder) })
            .OrderByDescending(x => x.Votes).ThenBy(x => x.Best).ThenBy(x => x.Id).ToList();
        var shown = await ShownAsync(wanted.Select(w => w.Id).ToList(), customerId, ct);
        return wanted.Where(w => shown.ContainsKey(w.Id)).Select(w => shown[w.Id]).Take(MaxBasketSuggestions).ToList();
    }

    /// <summary>The products in <paramref name="ids"/> that are on sale, with whether each can be bought now.</summary>
    private async Task<Dictionary<Guid, SuggestedProductDto>> ShownAsync(List<Guid> ids, Guid? customerId, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var suppliers = await OnlineSupply.LocationsAsync(db, options.Value, ct);
        var published = (await db.Set<ProductListing>().AsNoTracking().Where(l => ids.Contains(l.ProductId) && l.Published).Select(l => l.ProductId).ToListAsync(ct)).ToHashSet();
        var inStock = await ShopStock.InStockAsync(db, ids, suppliers, ct);
        var products = (await db.Set<Product>().AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name, p.Sku, p.Slug }).ToListAsync(ct)).Where(p => published.Contains(p.Id)).ToList();
        var shownIds = products.Select(p => p.Id).ToList();
        var prices = (await pricing.PricesAsync(customerId, shownIds, null, ct)).ToDictionary(x => x.ProductId);
        var images = await ShopImages.FirstAsync(db, shownIds, ct);
        return products.ToDictionary(p => p.Id, p => new SuggestedProductDto(p.Id, p.Name, p.Sku, p.Slug, prices[p.Id].Price, prices[p.Id].RegularPrice, inStock.Contains(p.Id), images.GetValueOrDefault(p.Id)));
    }
}
