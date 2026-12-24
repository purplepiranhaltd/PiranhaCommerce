using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class PriceBreakService(PiranhaCommerceDbContext db) : IPriceBreakService
{
    public async Task<IReadOnlyList<PriceBreakDto>?> ListAsync(Guid productId, CancellationToken ct = default)
    {
        var regular = await db.Set<Product>().AsNoTracking().Where(p => p.Id == productId).Select(p => (decimal?)p.Price).FirstOrDefaultAsync(ct);
        if (regular is null) return null;
        var groups = await db.Set<CustomerGroup>().AsNoTracking().ToDictionaryAsync(g => g.Id, g => g.Name, ct);
        return (await db.Set<ProductPriceBreak>().AsNoTracking().Where(b => b.ProductId == productId).ToListAsync(ct))
            .OrderBy(b => b.MinQuantity).ThenBy(b => b.GroupId.HasValue).ThenBy(b => groups.GetValueOrDefault(b.GroupId ?? Guid.Empty), StringComparer.OrdinalIgnoreCase)
            .Select(b => new PriceBreakDto(b.Id, b.MinQuantity, b.Price, b.Percent, b.GroupId, b.GroupId is { } g ? groups.GetValueOrDefault(g) : null, PriceBreaks.UnitPrice(b, regular.Value))).ToList();
    }

    public async Task<IReadOnlyList<PriceBreakDto>?> SetAsync(Guid productId, PriceBreaksInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        foreach (var b in input.Breaks) ModelValidator.ValidateOrThrow(b);
        if (!await db.Set<Product>().AnyAsync(p => p.Id == productId, ct)) return null;
        if (input.Breaks.GroupBy(b => (b.GroupId, b.MinQuantity)).Any(g => g.Count() > 1))
            throw new PiranhaCommerceValidationException(nameof(PriceBreaksInput.Breaks), "Each quantity can appear once for everyone and once for each group.");
        var groupIds = input.Breaks.Where(b => b.GroupId is not null).Select(b => b.GroupId!.Value).Distinct().ToList();
        if (groupIds.Count > 0 && await db.Set<CustomerGroup>().CountAsync(g => groupIds.Contains(g.Id), ct) != groupIds.Count)
            throw new PiranhaCommerceValidationException(nameof(PriceBreakInput.GroupId), "One of the customer groups does not exist.");

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteInTransactionAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                await db.DeleteTrackedAsync<ProductPriceBreak>(b => b.ProductId == productId, token);
                foreach (var b in input.Breaks.OrderBy(b => b.MinQuantity))
                    db.Add(new ProductPriceBreak { ProductId = productId, GroupId = b.GroupId, MinQuantity = b.MinQuantity, Price = b.Price, Percent = b.Percent });
                await db.SaveChangesAsync(token);
                return true;
            },
            async token => await db.Set<ProductPriceBreak>().AsNoTracking().CountAsync(b => b.ProductId == productId, token) == input.Breaks.Count,
            ct);
        return await ListAsync(productId, ct);
    }
}
