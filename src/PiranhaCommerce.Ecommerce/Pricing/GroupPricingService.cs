using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class GroupPricingService(PiranhaCommerceDbContext db, Microsoft.Extensions.Options.IOptions<EcommerceOptions> options, IServiceScopeFactory scopes, ILogger<GroupPricingService> logger) : IGroupPricingService
{
    private async Task<IReadOnlyList<ProductGroupPriceDto>> RowsAsync(Guid productId, decimal regular, CancellationToken ct)
    {
        var groups = await db.Set<CustomerGroup>().AsNoTracking().OrderBy(g => g.NormalizedName).Select(g => new { g.Id, g.Name, g.DiscountPercent }).ToListAsync(ct);
        var fixedPrices = await db.Set<GroupPrice>().AsNoTracking().Where(p => p.ProductId == productId).ToDictionaryAsync(p => p.GroupId, p => p.Price, ct);
        var discounts = (await db.Set<GroupCategoryDiscount>().AsNoTracking().ToListAsync(ct)).GroupBy(d => d.GroupId).ToDictionary(g => g.Key, g => g.ToDictionary(d => d.CategoryId, d => d.Percent));
        var parents = discounts.Count > 0 ? await db.Set<Category>().AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.ParentId, ct) : [];
        var mine = discounts.Count > 0 ? (await ProductVariants.CategoriesAsync(db, [productId], ct)).GetValueOrDefault(productId) ?? [] : [];
        return groups.Select(g =>
        {
            decimal? fixedPrice = fixedPrices.TryGetValue(g.Id, out var f) ? f : null;
            decimal? categoryPercent = discounts.TryGetValue(g.Id, out var gd) ? GroupPricing.CategoryPercent(mine, gd, parents) : null;
            var pct = categoryPercent ?? g.DiscountPercent;
            var price = fixedPrice ?? (pct > 0 ? GroupPricing.Percentage(regular, pct) : regular);
            return new ProductGroupPriceDto(g.Id, g.Name, g.DiscountPercent, fixedPrice, price, categoryPercent);
        }).ToList();
    }

    public async Task<IReadOnlyList<ProductGroupPriceDto>?> ListForProductAsync(Guid productId, CancellationToken ct = default)
    {
        var regular = await db.Set<Product>().AsNoTracking().Where(p => p.Id == productId).Select(p => (decimal?)p.Price).FirstOrDefaultAsync(ct);
        return regular is null ? null : await RowsAsync(productId, regular.Value, ct);
    }

    public async Task<ProductGroupPriceDto?> SetAsync(Guid productId, Guid groupId, GroupPriceInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (decimal.Round(input.Price, 4) != input.Price) throw new PiranhaCommerceValidationException(nameof(GroupPriceInput.Price), "A price can have at most 4 decimal places.");
        var regular = await db.Set<Product>().AsNoTracking().Where(p => p.Id == productId).Select(p => (decimal?)p.Price).FirstOrDefaultAsync(ct);
        if (regular is null || !await db.Set<CustomerGroup>().AnyAsync(g => g.Id == groupId, ct)) return null;

        // Update first, then insert if there was nothing to update; a concurrent insert of the same pair shows as a key clash and is retried as an update.
        var updated = await db.UpdateTrackedAsync<GroupPrice>(p => p.GroupId == groupId && p.ProductId == productId, p => p.Price = input.Price, ct);
        if (updated == 0)
        {
            try
            {
                db.Add(new GroupPrice { GroupId = groupId, ProductId = productId, Price = input.Price });
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
                await db.UpdateTrackedAsync<GroupPrice>(p => p.GroupId == groupId && p.ProductId == productId, p => p.Price = input.Price, ct);
            }
        }
        return (await RowsAsync(productId, regular.Value, ct)).First(r => r.GroupId == groupId);
    }

    public async Task<IReadOnlyList<GroupCategoryDiscountDto>?> ListCategoryDiscountsAsync(Guid groupId, CancellationToken ct = default)
    {
        if (!await db.Set<CustomerGroup>().AnyAsync(g => g.Id == groupId, ct)) return null;
        return await (from d in db.Set<GroupCategoryDiscount>().AsNoTracking()
                      join c in db.Set<Category>().AsNoTracking() on d.CategoryId equals c.Id
                      where d.GroupId == groupId
                      orderby c.Name
                      select new GroupCategoryDiscountDto(c.Id, c.Name, c.ParentId, d.Percent)).ToListAsync(ct);
    }

    public async Task<GroupCategoryDiscountDto?> SetCategoryDiscountAsync(Guid groupId, Guid categoryId, GroupCategoryDiscountInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (decimal.Round(input.Percent, 2) != input.Percent) throw new PiranhaCommerceValidationException(nameof(GroupCategoryDiscountInput.Percent), "The percentage can have at most 2 decimal places.");
        var category = await db.Set<Category>().AsNoTracking().Where(c => c.Id == categoryId).Select(c => new { c.Name, c.ParentId }).FirstOrDefaultAsync(ct);
        if (category is null || !await db.Set<CustomerGroup>().AnyAsync(g => g.Id == groupId, ct)) return null;

        var updated = await db.UpdateTrackedAsync<GroupCategoryDiscount>(d => d.GroupId == groupId && d.CategoryId == categoryId, d => d.Percent = input.Percent, ct);
        if (updated == 0)
        {
            try
            {
                db.Add(new GroupCategoryDiscount { GroupId = groupId, CategoryId = categoryId, Percent = input.Percent });
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
                await db.UpdateTrackedAsync<GroupCategoryDiscount>(d => d.GroupId == groupId && d.CategoryId == categoryId, d => d.Percent = input.Percent, ct);
            }
        }
        return new GroupCategoryDiscountDto(categoryId, category.Name, category.ParentId, input.Percent);
    }

    public async Task<bool> RemoveCategoryDiscountAsync(Guid groupId, Guid categoryId, CancellationToken ct = default) =>
        await db.DeleteTrackedAsync<GroupCategoryDiscount>(d => d.GroupId == groupId && d.CategoryId == categoryId, ct) > 0;

    public async Task<bool> RemoveAsync(Guid productId, Guid groupId, CancellationToken ct = default) =>
        await db.DeleteTrackedAsync<GroupPrice>(p => p.GroupId == groupId && p.ProductId == productId, ct) > 0;

    public async Task<IReadOnlyList<ShopperPriceDto>> PricesAsync(Guid? customerId, IReadOnlyCollection<Guid> productIds, string? countryCode = null, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(countryCode) && !System.Text.RegularExpressions.Regex.IsMatch(countryCode, "^[A-Za-z]{2}$"))
            throw new PiranhaCommerceValidationException("countryCode", "Use a two-letter country code such as GB.");
        var country = (string.IsNullOrWhiteSpace(countryCode) ? options.Value.DefaultCountryCode : countryCode)?.ToUpperInvariant();
        var ids = productIds.Distinct().Take(200).ToList();
        if (ids.Count == 0) return [];
        var regular = await db.Set<Product>().AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Price }).ToListAsync(ct);
        var effective = await GroupPricing.EffectiveAsync(db, customerId, regular.Select(r => (r.Id, r.Price)).ToList(), ct);
        var sales = await SalePricing.ActiveAsync(db, regular.Select(r => (r.Id, r.Price)).ToList(), ct);
        var rates = new Dictionary<Guid, decimal>();
        if (country is not null)
        {
            var defaultClass = await TaxLookup.DefaultClassAsync(db, ct);
            var classes = await TaxLookup.ClassesAsync(db, regular.Select(r => r.Id).ToList(), ct);
            var wanted = regular.ToDictionary(r => r.Id, r => classes.GetValueOrDefault(r.Id) ?? defaultClass);
            IReadOnlyDictionary<Guid, decimal> byClass;
            var key = "unknown";
            try
            {
                var asked = wanted.Values.Distinct().ToList();
                byClass = await TaxProviders.AskAsideAsync(scopes, TimeSpan.FromSeconds(Math.Clamp(options.Value.TaxQuoteTimeoutSeconds, 1, 60)),
                    (provider, token) => { key = provider.Key; return provider.RatesAsync(country.ToUpperInvariant(), asked, token); }, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                byClass = new Dictionary<Guid, decimal>(); // prices are still shown, without tax
                logger.LogWarning("Tax provider {Provider} could not give rates, so prices are shown without tax ({Reason}).", key, ex.GetType().Name);
            }
            foreach (var (id, classId) in wanted)
                if (byClass.TryGetValue(classId, out var rate)) rates[id] = rate;
        }
        var breaks = await PriceBreaks.ForShopperAsync(db, customerId, regular.ToDictionary(r => r.Id, r => r.Price), effective, ct);
        decimal? Gross(decimal price, Guid productId) => rates.TryGetValue(productId, out var rate) ? OrderPricing.IncludingTax(price, rate) : null;
        return regular.Select(r => new ShopperPriceDto(r.Id, r.Price, effective[r.Id], effective[r.Id] < r.Price,
            sales.TryGetValue(r.Id, out var sale) && sale.Price <= effective[r.Id] ? sale.EndsUtc : null,
            country, rates.TryGetValue(r.Id, out var rate) ? rate : null,
            Gross(effective[r.Id], r.Id),
            Gross(r.Price, r.Id),
            breaks.TryGetValue(r.Id, out var steps) ? steps.Select(b => new ShopperPriceBreakDto(b.MinQuantity, b.UnitPrice, Gross(b.UnitPrice, r.Id))).ToList() : null)).OrderBy(r => r.ProductId).ToList();
    }
}
