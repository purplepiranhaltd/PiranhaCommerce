using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Example.Warranty;

internal sealed class WarrantyService(PiranhaCommerceDbContext db) : IWarrantyService
{
    public async Task<WarrantyDto?> GetAsync(Guid productId, CancellationToken ct = default)
    {
        if (!await db.Set<Product>().AnyAsync(p => p.Id == productId, ct)) return null;
        var w = await db.Set<ProductWarranty>().AsNoTracking().FirstOrDefaultAsync(x => x.ProductId == productId, ct);
        return new WarrantyDto(productId, w?.Months ?? 0, w?.Terms);
    }

    public async Task<WarrantyDto?> SetAsync(Guid productId, WarrantyInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (!await db.Set<Product>().AnyAsync(p => p.Id == productId, ct)) return null;
        var w = await db.Set<ProductWarranty>().FirstOrDefaultAsync(x => x.ProductId == productId, ct);
        if (w is null) db.Add(w = new ProductWarranty { ProductId = productId });
        w.Months = input.Months;
        w.Terms = input.Terms;
        await db.SaveChangesAsync(ct);
        return new WarrantyDto(productId, w.Months, w.Terms);
    }
}
