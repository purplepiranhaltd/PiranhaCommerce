using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;

namespace PiranhaCommerce.Ecommerce;

/// <summary>New variants start with their parent's online listing (published or not, tax class, weight), so they can be bought straight away.</summary>
internal sealed class VariantListingHandler(PiranhaCommerce.Data.PiranhaCommerceDbContext db) : IVariantCreatedHandler
{
    public async Task OnCreatedAsync(Guid parentProductId, IReadOnlyCollection<Guid> variantProductIds, CancellationToken ct = default)
    {
        var parent = await db.Set<ProductListing>().AsNoTracking().FirstOrDefaultAsync(l => l.ProductId == parentProductId, ct);
        if (parent is null) return;
        foreach (var id in variantProductIds)
            db.Add(new ProductListing { ProductId = id, Published = parent.Published, TaxClassId = parent.TaxClassId, WeightGrams = parent.WeightGrams, MinOrderQuantity = parent.MinOrderQuantity, MaxOrderQuantity = parent.MaxOrderQuantity });
        await db.SaveChangesAsync(ct);
    }
}
