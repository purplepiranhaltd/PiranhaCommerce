using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class SaleService(PiranhaCommerceDbContext db) : ISaleService
{
    public async Task<IReadOnlyList<SaleDto>> ListAsync(SaleStatus? status, CancellationToken ct = default)
    {
        var sales = await db.Set<Sale>().AsNoTracking().OrderByDescending(s => s.StartsUtc).ThenBy(s => s.Id).ToListAsync(ct);
        var now = DateTimeOffset.UtcNow;
        if (status is { } wanted) sales = sales.Where(s => SalePricing.StatusOf(s.Enabled, s.StartsUtc, s.EndsUtc, now) == wanted).ToList();
        var result = new List<SaleDto>();
        foreach (var s in sales) result.Add(await ToDtoAsync(s, now, ct));
        return result;
    }

    public async Task<SaleDto?> GetAsync(Guid id, CancellationToken ct = default) =>
        await db.Set<Sale>().AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct) is { } s ? await ToDtoAsync(s, DateTimeOffset.UtcNow, ct) : null;

    public async Task<SaleDto> CreateAsync(SaleInput input, CancellationToken ct = default)
    {
        Check(input);
        var sale = new Sale { Name = input.Name.Trim(), StartsUtc = input.StartsUtc, EndsUtc = input.EndsUtc, Enabled = input.Enabled, Percent = input.Percent, AllProducts = input.AllProducts };
        db.Add(sale);
        await db.SaveChangesAsync(ct);
        return (await GetAsync(sale.Id, ct))!;
    }

    public async Task<SaleDto?> UpdateAsync(Guid id, SaleInput input, CancellationToken ct = default)
    {
        Check(input);
        var changed = await db.UpdateTrackedAsync<Sale>(s => s.Id == id, s =>
        {
            s.Name = input.Name.Trim(); s.StartsUtc = input.StartsUtc; s.EndsUtc = input.EndsUtc;
            s.Enabled = input.Enabled; s.Percent = input.Percent; s.AllProducts = input.AllProducts;
        }, ct);
        return changed == 0 ? null : await GetAsync(id, ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) => await db.DeleteTrackedAsync<Sale>(s => s.Id == id, ct) > 0;

    public async Task<SaleDto?> SetProductAsync(Guid saleId, Guid productId, SaleProductInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (input.Price is { } p && decimal.Round(p, 4) != p) throw new PiranhaCommerceValidationException(nameof(SaleProductInput.Price), "A price can have at most 4 decimal places.");
        if (!await db.Set<Sale>().AnyAsync(s => s.Id == saleId, ct) || !await db.Set<Product>().AnyAsync(x => x.Id == productId, ct)) return null;

        var updated = await db.UpdateTrackedAsync<SaleProduct>(x => x.SaleId == saleId && x.ProductId == productId, x => x.Price = input.Price, ct);
        if (updated == 0)
        {
            try
            {
                db.Add(new SaleProduct { SaleId = saleId, ProductId = productId, Price = input.Price });
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
                await db.UpdateTrackedAsync<SaleProduct>(x => x.SaleId == saleId && x.ProductId == productId, x => x.Price = input.Price, ct);
            }
        }
        return await GetAsync(saleId, ct);
    }

    public async Task<SaleDto?> RemoveProductAsync(Guid saleId, Guid productId, CancellationToken ct = default)
    {
        await db.DeleteTrackedAsync<SaleProduct>(x => x.SaleId == saleId && x.ProductId == productId, ct);
        return await GetAsync(saleId, ct);
    }

    public async Task<SaleDto?> AddCategoryAsync(Guid saleId, Guid categoryId, CancellationToken ct = default)
    {
        if (!await db.Set<Sale>().AnyAsync(s => s.Id == saleId, ct) || !await db.Set<Category>().AnyAsync(c => c.Id == categoryId, ct)) return null;
        if (!await db.Set<SaleCategory>().AnyAsync(c => c.SaleId == saleId && c.CategoryId == categoryId, ct))
        {
            try
            {
                db.Add(new SaleCategory { SaleId = saleId, CategoryId = categoryId });
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException) { db.ChangeTracker.Clear(); } // added at the same moment: it is there
        }
        return await GetAsync(saleId, ct);
    }

    public async Task<SaleDto?> RemoveCategoryAsync(Guid saleId, Guid categoryId, CancellationToken ct = default)
    {
        await db.DeleteTrackedAsync<SaleCategory>(c => c.SaleId == saleId && c.CategoryId == categoryId, ct);
        return await GetAsync(saleId, ct);
    }

    private static void Check(SaleInput input)
    {
        ModelValidator.ValidateOrThrow(input);
        if (string.IsNullOrWhiteSpace(input.Name)) throw new PiranhaCommerceValidationException(nameof(SaleInput.Name), "A sale needs a name.");
        if (decimal.Round(input.Percent, 2) != input.Percent) throw new PiranhaCommerceValidationException(nameof(SaleInput.Percent), "The percentage can have at most 2 decimal places.");
        if (input.EndsUtc <= input.StartsUtc) throw new PiranhaCommerceValidationException(nameof(SaleInput.EndsUtc), "The sale must end after it starts.");
    }

    private async Task<SaleDto> ToDtoAsync(Sale s, DateTimeOffset now, CancellationToken ct)
    {
        var products = await (from sp in db.Set<SaleProduct>().AsNoTracking()
                              join p in db.Set<Product>().AsNoTracking() on sp.ProductId equals p.Id
                              where sp.SaleId == s.Id
                              orderby p.Name
                              select new SaleProductDto(p.Id, p.Name, p.Sku, p.Price, sp.Price)).ToListAsync(ct);
        var categories = await (from sc in db.Set<SaleCategory>().AsNoTracking()
                                join c in db.Set<Category>().AsNoTracking() on sc.CategoryId equals c.Id
                                where sc.SaleId == s.Id
                                orderby c.Name
                                select new SaleCategoryDto(c.Id, c.Name)).ToListAsync(ct);
        return new SaleDto(s.Id, s.Name, s.StartsUtc, s.EndsUtc, s.Enabled, s.Percent, s.AllProducts, SalePricing.StatusOf(s.Enabled, s.StartsUtc, s.EndsUtc, now), products, categories);
    }
}
