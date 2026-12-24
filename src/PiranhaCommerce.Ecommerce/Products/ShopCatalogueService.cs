using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ShopCatalogueService(PiranhaCommerceDbContext db, IGroupPricingService pricing, IReviewService reviews, IOptions<EcommerceOptions> options) : IShopCatalogueService
{
    public const int LowStockAt = 5;

    private Task<List<Guid>> SuppliersAsync(CancellationToken ct) => OnlineSupply.LocationsAsync(db, options.Value, ct);

    private sealed record CategoryRow(Guid Id, string Name, string? Slug, string? Description, string? MetaTitle, string? MetaDescription, Guid? ParentId, int DisplayOrder);

    private async Task<List<CategoryRow>> ActiveCategoriesAsync(CancellationToken ct)
    {
        var all = await db.Set<Category>().AsNoTracking().OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.Name, c.Slug, c.Description, c.MetaTitle, c.MetaDescription, c.ParentId, c.DisplayOrder, c.Active }).ToListAsync(ct);
        var byId = all.ToDictionary(c => c.Id);
        bool Shown(Guid? id, int depth = 0) => id is null || (depth < 100 && byId.TryGetValue(id.Value, out var c) && c.Active && Shown(c.ParentId, depth + 1));
        return all.Where(c => c.Active && Shown(c.ParentId)).Select(c => new CategoryRow(c.Id, c.Name, c.Slug, c.Description, c.MetaTitle, c.MetaDescription, c.ParentId, c.DisplayOrder)).ToList();
    }

    /// <summary>Products a shopper can see in listings: published and not a variant (a variant is reached through its parent).</summary>
    private IQueryable<Product> Listed() => db.Set<Product>().AsNoTracking()
        .Where(p => db.Set<ProductListing>().Any(l => l.ProductId == p.Id && l.Published) && !db.Set<ProductVariant>().Any(v => v.ProductId == p.Id));

    public async Task<IReadOnlyList<ShopCategoryDto>> CategoriesAsync(CancellationToken ct = default)
    {
        var rows = await ActiveCategoriesAsync(ct);
        var links = await Listed().SelectMany(p => db.Set<ProductCategory>().Where(c => c.ProductId == p.Id).Select(c => new { c.CategoryId, ProductId = p.Id })).ToListAsync(ct);
        var direct = links.GroupBy(l => l.CategoryId).ToDictionary(g => g.Key, g => g.Select(l => l.ProductId).ToHashSet());
        var children = rows.ToLookup(r => r.ParentId);

        (ShopCategoryDto Dto, HashSet<Guid> Products) Build(CategoryRow row)
        {
            var products = new HashSet<Guid>(direct.GetValueOrDefault(row.Id) ?? []);
            var kids = new List<ShopCategoryDto>();
            foreach (var child in children[row.Id])
            {
                var (dto, childProducts) = Build(child);
                kids.Add(dto);
                products.UnionWith(childProducts);
            }
            return (new ShopCategoryDto(row.Id, row.Name, row.Slug, row.Description, row.MetaTitle, row.MetaDescription, products.Count, kids), products);
        }

        var known = rows.Select(r => r.Id).ToHashSet();
        return rows.Where(r => r.ParentId is null || !known.Contains(r.ParentId.Value)).Select(r => Build(r).Dto).ToList();
    }

    /// <summary>Active brands as a shopper sees them: not switched off.</summary>
    private async Task<List<BrandRow>> ShownBrandsAsync(CancellationToken ct) =>
        (await db.Set<Brand>().AsNoTracking().Where(b => b.Active).OrderBy(b => b.DisplayOrder).ThenBy(b => b.Name).ThenBy(b => b.Id)
            .Select(b => new BrandRow(b.Id, b.Name, b.Slug, b.Description, b.MetaTitle, b.MetaDescription)).ToListAsync(ct));

    private sealed record BrandRow(Guid Id, string Name, string? Slug, string? Description, string? MetaTitle, string? MetaDescription)
    {
        public string Key => Slug ?? Id.ToString();
    }

    private const string BrandFacet = "brand";

    private static string SpecFacet(string attributeSlug) => "spec:" + attributeSlug;

    private sealed record SpecAttributeRow(Guid Id, string Name, string Slug, List<SpecValueRow> Values);
    private sealed record SpecValueRow(Guid Id, string Value, string Slug);

    /// <summary>The attributes shoppers can filter by that have at least one value, with their values in display order.</summary>
    private async Task<List<SpecAttributeRow>> FilterableSpecsAsync(CancellationToken ct)
    {
        var attributes = await db.Set<SpecAttribute>().AsNoTracking().Where(a => a.Filterable).OrderBy(a => a.DisplayOrder).ThenBy(a => a.Name).ThenBy(a => a.Id)
            .Select(a => new { a.Id, a.Name, a.Slug }).ToListAsync(ct);
        var ids = attributes.Select(a => a.Id).ToList();
        var values = await db.Set<SpecValue>().AsNoTracking().Where(v => ids.Contains(v.AttributeId)).OrderBy(v => v.DisplayOrder).ThenBy(v => v.Value).ThenBy(v => v.Id)
            .Select(v => new { v.Id, v.AttributeId, v.Value, v.Slug }).ToListAsync(ct);
        return attributes.Select(a => new SpecAttributeRow(a.Id, a.Name, a.Slug, values.Where(v => v.AttributeId == a.Id).Select(v => new SpecValueRow(v.Id, v.Value, v.Slug)).ToList()))
            .Where(a => a.Values.Count > 0).ToList();
    }

    /// <summary>Splits <c>attribute:value</c> keys into the chosen value slugs of each attribute, lower-cased.</summary>
    private static Dictionary<string, HashSet<string>> ChosenSpecs(IEnumerable<string> specs)
    {
        var chosen = new Dictionary<string, HashSet<string>>();
        foreach (var raw in specs)
        {
            var at = raw.IndexOf(':');
            if (at <= 0 || at == raw.Length - 1) continue;
            var attribute = raw[..at].Trim().ToLowerInvariant();
            var value = raw[(at + 1)..].Trim().ToLowerInvariant();
            if (attribute.Length == 0 || value.Length == 0) continue;
            if (!chosen.TryGetValue(attribute, out var set)) chosen[attribute] = set = [];
            set.Add(value);
        }
        return chosen;
    }

    /// <summary>
    /// The products a query selects, as a query to count or page. Null when nothing can match (an unknown category, or brands that match none).
    /// <paramref name="leaveOut"/> names a facet whose own filter is skipped, so its counts show the alternatives.
    /// </summary>
    private async Task<IQueryable<Product>?> FilteredAsync(ShopProductQuery q, string? leaveOut, CancellationToken ct)
    {
        var query = Listed();

        if (q.CategoryId is not null || !string.IsNullOrWhiteSpace(q.CategorySlug))
        {
            var rows = await ActiveCategoriesAsync(ct);
            var slug = q.CategorySlug?.Trim().ToLowerInvariant();
            var root = rows.FirstOrDefault(r => q.CategoryId is not null ? r.Id == q.CategoryId : r.Slug == slug);
            if (root is null) return null;
            var ids = new HashSet<Guid> { root.Id };
            for (var grew = true; grew;) { grew = false; foreach (var r in rows.Where(r => r.ParentId is { } p && ids.Contains(p))) grew |= ids.Add(r.Id); }
            var inCategories = ids.ToList();
            query = query.Where(p => db.Set<ProductCategory>().Any(c => c.ProductId == p.Id && inCategories.Contains(c.CategoryId)));
        }

        foreach (var word in (q.Search ?? "").ToLowerInvariant().Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries).Take(8))
        {
            var w = word; // ToLower on both sides: case-insensitive on every provider
            query = query.Where(p => p.Name.ToLower().Contains(w) || (p.Sku != null && p.Sku.ToLower().Contains(w)) || (p.Description != null && p.Description.ToLower().Contains(w))
                || db.Set<ProductTag>().Any(l => l.ProductId == p.Id && db.Set<Tag>().Any(t => t.Id == l.TagId && t.Name.ToLower().Contains(w))));
        }

        if (q.MinPrice is { } min) query = query.Where(p => p.Price >= min);
        if (q.MaxPrice is { } max) query = query.Where(p => p.Price <= max);
        if (q.InStockOnly)
        {
            var suppliers = await SuppliersAsync(ct);
            query = query.Where(p => db.Set<StockLevel>().Any(l => suppliers.Contains(l.LocationId) && l.Quantity > 0
                && (l.ProductId == p.Id || db.Set<ProductVariant>().Any(v => v.ParentProductId == p.Id && v.ProductId == l.ProductId))));
        }

        if (leaveOut != BrandFacet && q.Brands.Count > 0)
        {
            var wanted = q.Brands.Select(b => b.Trim().ToLowerInvariant()).Where(b => b.Length > 0).ToHashSet();
            var matching = (await ShownBrandsAsync(ct)).Where(b => wanted.Contains(b.Key.ToLowerInvariant())).Select(b => (Guid?)b.Id).ToList();
            if (matching.Count == 0) return null;
            query = query.Where(p => matching.Contains(p.BrandId));
        }

        if (q.Tags.Count > 0)
        {
            var wanted = q.Tags.Select(t => t.Trim().ToLowerInvariant()).Where(t => t.Length > 0).ToList();
            var tagIds = await db.Set<Tag>().AsNoTracking().Where(t => wanted.Contains(t.Slug)).Select(t => t.Id).ToListAsync(ct);
            if (tagIds.Count == 0) return null;
            query = query.Where(p => db.Set<ProductTag>().Any(l => l.ProductId == p.Id && tagIds.Contains(l.TagId)));
        }

        if (q.Specs.Count > 0)
        {
            var chosen = ChosenSpecs(q.Specs);
            foreach (var attribute in await FilterableSpecsAsync(ct))
            {
                if (leaveOut == SpecFacet(attribute.Slug) || !chosen.TryGetValue(attribute.Slug, out var wanted)) continue;
                var valueIds = attribute.Values.Where(v => wanted.Contains(v.Slug)).Select(v => v.Id).ToList();
                if (valueIds.Count == 0) return null;
                query = query.Where(p => db.Set<ProductSpecValue>().Any(l => l.ProductId == p.Id && valueIds.Contains(l.ValueId)));
            }
        }

        return query;
    }

    public async Task<IReadOnlyList<ShopBrandDto>> BrandsAsync(CancellationToken ct = default)
    {
        var counts = await Listed().Where(p => p.BrandId != null).GroupBy(p => p.BrandId).Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync(ct);
        var n = counts.ToDictionary(c => c.Id!.Value, c => c.N);
        return (await ShownBrandsAsync(ct)).Where(b => n.ContainsKey(b.Id)).Select(b => new ShopBrandDto(b.Id, b.Name, b.Slug, b.Description, b.MetaTitle, b.MetaDescription, n[b.Id])).ToList();
    }

    public async Task<IReadOnlyList<ShopTagDto>> TagsAsync(CancellationToken ct = default)
    {
        var counts = await Listed().SelectMany(p => db.Set<ProductTag>().Where(l => l.ProductId == p.Id).Select(l => l.TagId)).GroupBy(id => id)
            .Select(g => new { Id = g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.N, ct);
        var ids = counts.Keys.ToList();
        var tags = await db.Set<Tag>().AsNoTracking().Where(t => ids.Contains(t.Id)).Select(t => new { t.Id, t.Name, t.Slug }).ToListAsync(ct);
        return tags.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ThenBy(t => t.Name, StringComparer.Ordinal).ThenBy(t => t.Id).Select(t => new ShopTagDto(t.Id, t.Name, t.Slug, counts[t.Id])).ToList();
    }

    public async Task<IReadOnlyList<ShopFacetDto>> FacetsAsync(ShopProductQuery q, CancellationToken ct = default)
    {
        var facets = new List<ShopFacetDto>();

        if (await FilteredAsync(q, BrandFacet, ct) is { } forBrands)
        {
            var counts = await forBrands.Where(p => p.BrandId != null).GroupBy(p => p.BrandId).Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync(ct);
            var n = counts.ToDictionary(c => c.Id!.Value, c => c.N);
            var chosen = q.Brands.Select(b => b.Trim().ToLowerInvariant()).ToHashSet();
            var values = (await ShownBrandsAsync(ct))
                .Select(b => new ShopFacetValueDto(b.Key, b.Name, n.GetValueOrDefault(b.Id), chosen.Contains(b.Key.ToLowerInvariant())))
                .Where(v => v.Count > 0 || v.Selected).ToList();
            if (values.Count > 0) facets.Add(new ShopFacetDto(BrandFacet, "Brand", values));
        }

        var chosenSpecs = ChosenSpecs(q.Specs);
        foreach (var attribute in await FilterableSpecsAsync(ct))
        {
            if (await FilteredAsync(q, SpecFacet(attribute.Slug), ct) is not { } forAttribute) continue;
            var valueIds = attribute.Values.Select(v => v.Id).ToList();
            var n = await db.Set<ProductSpecValue>().AsNoTracking().Where(l => valueIds.Contains(l.ValueId) && forAttribute.Select(p => p.Id).Contains(l.ProductId))
                .GroupBy(l => l.ValueId).Select(g => new { Id = g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.N, ct);
            var picked = chosenSpecs.GetValueOrDefault(attribute.Slug) ?? [];
            var values = attribute.Values.Select(v => new ShopFacetValueDto(attribute.Slug + ":" + v.Slug, v.Value, n.GetValueOrDefault(v.Id), picked.Contains(v.Slug)))
                .Where(v => v.Count > 0 || v.Selected).ToList();
            if (values.Count > 0) facets.Add(new ShopFacetDto("spec", attribute.Name, values, attribute.Slug));
        }

        return facets;
    }

    public async Task<PagedResult<ShopProductSummaryDto>> ListAsync(ShopProductQuery q, Guid? customerId, CancellationToken ct = default)
    {
        var (page, size) = Paging.Normalize(q.Page, q.PageSize);
        if (await FilteredAsync(q, null, ct) is not { } query) return new PagedResult<ShopProductSummaryDto>([], page, size, 0);

        var total = await query.CountAsync(ct);
        var ordered = q.Sort switch
        {
            ShopSort.PriceLowToHigh => query.OrderBy(p => p.Price).ThenBy(p => p.Name).ThenBy(p => p.Id),
            ShopSort.PriceHighToLow => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name).ThenBy(p => p.Id),
            ShopSort.Newest => query.OrderByDescending(p => p.CreatedUtc).ThenBy(p => p.Name).ThenBy(p => p.Id),
            _ => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
        };
        var products = await ordered.Skip((page - 1) * size).Take(size).Select(p => new { p.Id, p.Name, p.Sku, p.Slug, p.Description, p.BrandId }).ToListAsync(ct);
        var parentIds = products.Select(p => p.Id).ToList();

        var variants = await PublishedVariantsAsync(parentIds, ct);
        var priced = parentIds.Concat(variants.Values.SelectMany(v => v)).ToList();
        var prices = (await pricing.PricesAsync(customerId, priced, q.CountryCode, ct)).ToDictionary(x => x.ProductId);
        var stock = await StockAsync(priced, ct);
        var images = await FirstImagesAsync(parentIds, ct);
        var review = await reviews.SummariesAsync(parentIds, ct);
        var shownBrands = (await ShownBrandsAsync(ct)).ToDictionary(b => b.Id);

        var items = products.Select(p =>
        {
            var vs = variants.GetValueOrDefault(p.Id) ?? [];
            var (price, available, left) = Summarise(p.Id, vs, prices, stock);
            var (n, avg) = review.GetValueOrDefault(p.Id);
            return new ShopProductSummaryDto(p.Id, p.Name, p.Sku, p.Slug, Shorten(p.Description), price, vs.Count > 0, available, left, images.GetValueOrDefault(p.Id), n, avg, BrandRef(p.BrandId, shownBrands));
        }).ToList();
        return new PagedResult<ShopProductSummaryDto>(items, page, size, total);
    }

    private static ShopBrandRefDto? BrandRef(Guid? id, Dictionary<Guid, BrandRow> shown) =>
        id is { } b && shown.TryGetValue(b, out var row) ? new ShopBrandRefDto(row.Id, row.Name, row.Slug) : null;

    public async Task<ShopProductDto?> GetAsync(Guid productId, Guid? customerId, string? countryCode = null, CancellationToken ct = default)
    {
        var parentId = await db.Set<ProductVariant>().AsNoTracking().Where(v => v.ProductId == productId).Select(v => (Guid?)v.ParentProductId).FirstOrDefaultAsync(ct);
        return await BuildAsync(parentId ?? productId, parentId is null ? null : productId, customerId, countryCode, ct);
    }

    public async Task<ShopProductDto?> GetBySlugAsync(string slug, Guid? customerId, string? countryCode = null, CancellationToken ct = default)
    {
        var s = (slug ?? "").Trim().ToLowerInvariant();
        if (s.Length == 0) return null;
        var id = await db.Set<Product>().AsNoTracking().Where(p => p.Slug == s).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
        return id is null ? null : await GetAsync(id.Value, customerId, countryCode, ct);
    }

    private async Task<ShopProductDto?> BuildAsync(Guid id, Guid? selectedVariant, Guid? customerId, string? countryCode, CancellationToken ct)
    {
        var product = await db.Set<Product>().AsNoTracking().Where(p => p.Id == id).FirstOrDefaultAsync(ct);
        var listing = await db.Set<ProductListing>().AsNoTracking().FirstOrDefaultAsync(l => l.ProductId == id && l.Published, ct);
        if (product is null || listing is null || await db.Set<ProductVariant>().AnyAsync(v => v.ProductId == id, ct)) return null;

        var variantIds = (await PublishedVariantsAsync([id], ct)).GetValueOrDefault(id) ?? [];
        var all = new List<Guid>(variantIds) { id };
        var prices = (await pricing.PricesAsync(customerId, all, countryCode, ct)).ToDictionary(x => x.ProductId);
        var stock = await StockAsync(all, ct);
        var (price, available, left) = Summarise(id, variantIds, prices, stock);

        var imageRows = await db.Set<ProductImage>().AsNoTracking().Where(i => all.Contains(i.ProductId)).OrderBy(i => i.Position).ThenBy(i => i.Id).ToListAsync(ct);
        ShopImageDto Image(ProductImage i) => new(i.Id, ProductImageUrls.Prefix + i.Id, i.AltText, i.Width, i.Height);

        var options = new List<ProductOptionDto>();
        var variants = new List<ShopVariantDto>();
        if (variantIds.Count > 0)
        {
            var optionRows = await db.Set<ProductOption>().AsNoTracking().Where(o => o.ProductId == id).OrderBy(o => o.Position).ThenBy(o => o.Id).ToListAsync(ct);
            var optionIds = optionRows.Select(o => o.Id).ToList();
            var valueRows = await db.Set<ProductOptionValue>().AsNoTracking().Where(v => optionIds.Contains(v.OptionId)).OrderBy(v => v.Position).ThenBy(v => v.Id).ToListAsync(ct);
            foreach (var o in optionRows) options.Add(new ProductOptionDto(o.Id, o.Name, valueRows.Where(v => v.OptionId == o.Id).Select(v => new OptionValueDto(v.Id, v.Value)).ToList()));

            var chosen = await db.Set<ProductVariantValue>().AsNoTracking().Where(v => variantIds.Contains(v.ProductId)).ToListAsync(ct);
            var names = await db.Set<Product>().AsNoTracking().Where(p => variantIds.Contains(p.Id)).Select(p => new { p.Id, p.Name, p.Sku }).ToDictionaryAsync(p => p.Id, ct);
            foreach (var vid in variantIds)
            {
                var values = options.SelectMany(o => chosen.Where(c => c.ProductId == vid && c.OptionId == o.Id)
                    .Select(c => new VariantValueDto(o.Id, o.Name, c.OptionValueId, o.Values.First(x => x.Id == c.OptionValueId).Value))).ToList();
                var (vp, va, vl) = Summarise(vid, [], prices, stock);
                variants.Add(new ShopVariantDto(vid, names[vid].Name, names[vid].Sku, values, vp, va, vl, imageRows.Where(i => i.ProductId == vid).Select(Image).ToList()));
            }
            variants = variants.OrderBy(v => string.Join("/", v.Values.Select(x => options.First(o => o.Id == x.OptionId).Values.ToList().FindIndex(y => y.Id == x.ValueId).ToString("D4")))).ToList();
        }

        var categories = await ActiveCategoriesAsync(ct);
        var inCategory = await db.Set<ProductCategory>().AsNoTracking().Where(c => c.ProductId == id).Select(c => c.CategoryId).ToListAsync(ct);
        var refs = categories.Where(c => inCategory.Contains(c.Id)).Select(c => new ShopCategoryRefDto(c.Id, c.Name, c.Slug)).ToList();
        var summary = await reviews.SummaryAsync(id, ct) ?? new ReviewSummaryDto(id, 0, 0m, [0, 0, 0, 0, 0]);

        return new ShopProductDto(id, product.Name, product.Sku, product.Slug, product.Description, product.MetaTitle, product.MetaDescription, price, variants.Count > 0,
            available, left, listing.MinOrderQuantity, listing.MaxOrderQuantity, imageRows.Where(i => i.ProductId == id).Select(Image).ToList(), refs, options, variants, summary, selectedVariant,
            BrandRef(product.BrandId, (await ShownBrandsAsync(ct)).ToDictionary(b => b.Id)), await SpecsOfAsync(id, ct), await TagsOfAsync(id, ct));
    }

    private async Task<IReadOnlyList<ShopTagRefDto>> TagsOfAsync(Guid productId, CancellationToken ct) =>
        await db.Set<ProductTag>().AsNoTracking().Where(l => l.ProductId == productId).Join(db.Set<Tag>(), l => l.TagId, t => t.Id, (l, t) => new { t.Name, t.Slug })
            .Select(t => new ShopTagRefDto(t.Name, t.Slug)).ToListAsync(ct) is { } rows ? rows.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ThenBy(t => t.Name, StringComparer.Ordinal).ToList() : [];

    /// <summary>The product's specification table: each attribute it has values for (filterable or not), by display order.</summary>
    private async Task<IReadOnlyList<ShopSpecDto>> SpecsOfAsync(Guid productId, CancellationToken ct)
    {
        var rows = await db.Set<ProductSpecValue>().AsNoTracking().Where(l => l.ProductId == productId)
            .Join(db.Set<SpecValue>(), l => l.ValueId, v => v.Id, (l, v) => v)
            .Join(db.Set<SpecAttribute>(), v => v.AttributeId, a => a.Id, (v, a) => new { a.Name, a.Slug, AttributeOrder = a.DisplayOrder, v.Value, ValueOrder = v.DisplayOrder })
            .ToListAsync(ct);
        return rows.GroupBy(r => new { r.Name, r.Slug, r.AttributeOrder }).OrderBy(g => g.Key.AttributeOrder).ThenBy(g => g.Key.Name)
            .Select(g => new ShopSpecDto(g.Key.Name, g.Key.Slug, g.OrderBy(r => r.ValueOrder).ThenBy(r => r.Value).Select(r => r.Value).ToList())).ToList();
    }

    /// <summary>The cheapest price among the variants (or the product's own), whether any can be bought, and how many are left when few are.</summary>
    private static (ShopperPriceDto Price, bool Available, int? Left) Summarise(
        Guid id, IReadOnlyList<Guid> variants, Dictionary<Guid, ShopperPriceDto> prices, Dictionary<Guid, decimal> stock)
    {
        var buyable = variants.Count > 0 ? variants : [id];
        var price = buyable.Where(prices.ContainsKey).Select(b => prices[b]).OrderBy(p => p.Price).FirstOrDefault() ?? prices.GetValueOrDefault(id) ?? new ShopperPriceDto(id, 0m, 0m, false);
        var quantity = buyable.Sum(b => Math.Max(0m, stock.GetValueOrDefault(b)));
        var available = buyable.Any(b => stock.GetValueOrDefault(b) > 0);
        return (price, available, available && variants.Count == 0 && quantity <= LowStockAt ? (int)Math.Floor(quantity) : null);
    }

    private async Task<Dictionary<Guid, List<Guid>>> PublishedVariantsAsync(IReadOnlyCollection<Guid> parentIds, CancellationToken ct)
    {
        if (parentIds.Count == 0) return [];
        var rows = await db.Set<ProductVariant>().AsNoTracking().Where(v => parentIds.Contains(v.ParentProductId) && db.Set<ProductListing>().Any(l => l.ProductId == v.ProductId && l.Published))
            .Select(v => new { v.ParentProductId, v.ProductId }).ToListAsync(ct);
        return rows.GroupBy(r => r.ParentProductId).ToDictionary(g => g.Key, g => g.Select(r => r.ProductId).OrderBy(x => x).ToList());
    }

    private async Task<Dictionary<Guid, decimal>> StockAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        var suppliers = await SuppliersAsync(ct);
        return await db.Set<StockLevel>().AsNoTracking().Where(l => ids.Contains(l.ProductId) && suppliers.Contains(l.LocationId) && l.Quantity > 0)
            .GroupBy(l => l.ProductId).Select(g => new { g.Key, Quantity = g.Sum(l => l.Quantity) }).ToDictionaryAsync(x => x.Key, x => x.Quantity, ct);
    }

    private Task<Dictionary<Guid, ShopImageDto>> FirstImagesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) => ShopImages.FirstAsync(db, ids, ct);

    private static string? Shorten(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var t = text.Trim();
        var firstLine = t.Split('\n', 2)[0].Trim();
        return firstLine.Length <= 160 ? firstLine : firstLine[..157].TrimEnd() + "...";
    }
}
