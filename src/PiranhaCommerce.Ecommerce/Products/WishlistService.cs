using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class WishlistService(PiranhaCommerceDbContext db, IOptions<EcommerceOptions> options, IGroupPricingService pricing) : IWishlistService
{
    /// <summary>The most products one wishlist holds.</summary>
    public const int MaxItems = 200;

    public async Task<IReadOnlyList<WishlistItemDto>> ListAsync(Guid customerId, CancellationToken ct = default)
    {
        var items = await db.Set<WishlistItem>().AsNoTracking().Where(i => i.CustomerId == customerId).OrderByDescending(i => i.AddedUtc).ThenBy(i => i.Id).ToListAsync(ct);
        if (items.Count == 0) return [];
        var ids = items.Select(i => i.ProductId).ToList();
        var suppliers = await OnlineSupply.LocationsAsync(db, options.Value, ct);
        var products = await db.Set<Product>().AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name, p.Sku, p.Slug }).ToDictionaryAsync(p => p.Id, ct);
        var prices = (await pricing.PricesAsync(customerId, ids, null, ct)).ToDictionary(x => x.ProductId);
        var images = await ShopImages.FirstAsync(db, ids, ct);
        var published = (await db.Set<ProductListing>().AsNoTracking().Where(l => ids.Contains(l.ProductId) && l.Published).Select(l => l.ProductId).ToListAsync(ct)).ToHashSet();
        var inStock = await ShopStock.InStockAsync(db, ids, suppliers, ct);
        return items.Where(i => products.ContainsKey(i.ProductId)).Select(i =>
        {
            var p = products[i.ProductId];
            var isPublished = published.Contains(i.ProductId);
            var price = prices[i.ProductId];
            return new WishlistItemDto(i.ProductId, p.Name, p.Sku, p.Slug, price.Price, price.RegularPrice, i.PriceWhenAdded, isPublished, isPublished && inStock.Contains(i.ProductId), i.AddedUtc, images.GetValueOrDefault(i.ProductId));
        }).ToList();
    }

    public async Task<WishlistItemDto> AddAsync(Guid customerId, Guid productId, CancellationToken ct = default)
    {
        var product = await db.Set<Product>().AsNoTracking().Where(p => p.Id == productId).Select(p => new { p.Id }).FirstOrDefaultAsync(ct);
        if (product is null || !await db.Set<ProductListing>().AsNoTracking().AnyAsync(l => l.ProductId == productId && l.Published, ct))
            throw new PiranhaCommerceValidationException(nameof(WishlistAddInput.ProductId), "That product cannot be added to a wishlist.");

        if (!await db.Set<WishlistItem>().AnyAsync(i => i.CustomerId == customerId && i.ProductId == productId, ct))
        {
            if (await db.Set<WishlistItem>().CountAsync(i => i.CustomerId == customerId, ct) >= MaxItems)
                throw new PiranhaCommerceConflictException($"A wishlist holds up to {MaxItems} products. Remove some first.");
            db.Add(new WishlistItem { CustomerId = customerId, ProductId = productId, AddedUtc = DateTimeOffset.UtcNow, PriceWhenAdded = (await pricing.PricesAsync(customerId, [productId], null, ct)).First().Price });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException) { db.ChangeTracker.Clear(); } // the same product added twice at once: the unique index keeps one
        }
        return (await ListAsync(customerId, ct)).First(i => i.ProductId == productId);
    }

    public async Task<bool> RemoveAsync(Guid customerId, Guid productId, CancellationToken ct = default) =>
        await db.Set<WishlistItem>().Where(i => i.CustomerId == customerId && i.ProductId == productId).ExecuteDeleteAsync(ct) > 0;

    public async Task<int> ClearAsync(Guid customerId, CancellationToken ct = default) =>
        await db.Set<WishlistItem>().Where(i => i.CustomerId == customerId).ExecuteDeleteAsync(ct);

    public async Task<IReadOnlyList<WishlistDemandDto>> DemandAsync(CancellationToken ct = default)
    {
        var counts = await db.Set<WishlistItem>().AsNoTracking().GroupBy(i => i.ProductId).Select(g => new { ProductId = g.Key, N = g.Count() })
            .OrderByDescending(x => x.N).Take(500).ToListAsync(ct);
        var ids = counts.Select(c => c.ProductId).ToList();
        var products = await db.Set<Product>().AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name, p.Sku }).ToListAsync(ct);
        return counts.Join(products, c => c.ProductId, p => p.Id, (c, p) => new WishlistDemandDto(p.Id, p.Name, p.Sku, c.N))
            .OrderByDescending(d => d.Wishlists).ThenBy(d => d.Name, StringComparer.Ordinal).ToList();
    }
}
