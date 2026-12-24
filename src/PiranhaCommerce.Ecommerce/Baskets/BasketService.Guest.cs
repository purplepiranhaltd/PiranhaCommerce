using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Ecommerce;

internal sealed partial class BasketService : IGuestBasketService
{
    public async Task<bool> IsGuestBasketAsync(Guid basketId, CancellationToken ct = default) =>
        await db.Set<Basket>().AsNoTracking().AnyAsync(b => b.Id == basketId && b.CustomerId == null, ct);

    public async Task<BasketDto?> MergeAsync(Guid basketId, Guid fromBasketId, Guid customerId, CancellationToken ct = default)
    {
        if (basketId == fromBasketId) return null;
        if (!await db.Set<Basket>().AsNoTracking().AnyAsync(b => b.Id == basketId && b.CustomerId == customerId, ct)) return null;

        var strategy = db.Database.CreateExecutionStrategy();
        bool merged;
        try
        {
            merged = await strategy.ExecuteInTransactionAsync(
                async token =>
                {
                    db.ChangeTracker.Clear();
                    var now = (DateTimeOffset?)DateTimeOffset.UtcNow;

                    // Take the guest basket first: of two merges of the same one, exactly one gets a row here, and the lock is held to commit.
                    var took = await db.Set<Basket>().Where(b => b.Id == fromBasketId && b.CustomerId == null && b.Status == BasketStatus.Open)
                        .ExecuteUpdateAsync(s => s.SetProperty(b => b.UpdatedUtc, now), token);
                    if (took == 0) return false;
                    var held = await db.Set<Basket>().Where(b => b.Id == basketId && b.CustomerId == customerId && b.Status == BasketStatus.Open)
                        .ExecuteUpdateAsync(s => s.SetProperty(b => b.UpdatedUtc, now), token);
                    if (held == 0) return false;

                    var incoming = await db.Set<BasketLine>().AsNoTracking().Where(l => l.BasketId == fromBasketId).Select(l => new { l.ProductId, l.Quantity }).ToListAsync(token);
                    var ids = incoming.Select(l => l.ProductId).ToList();
                    var sellable = (await db.Set<ProductListing>().AsNoTracking().Where(l => l.Published && ids.Contains(l.ProductId)).Select(l => l.ProductId).ToListAsync(token)).ToHashSet();
                    var existing = await db.Set<BasketLine>().AsNoTracking().Where(l => l.BasketId == basketId).ToDictionaryAsync(l => l.ProductId, l => l.Quantity, token);

                    // Quantities add up (never past the limit for one line). A product that can no longer be bought is left behind.
                    foreach (var line in incoming.Where(l => sellable.Contains(l.ProductId)))
                    {
                        if (existing.TryGetValue(line.ProductId, out var have))
                        {
                            var total = (int)Math.Min((long)have + line.Quantity, BasketLineInput.Max);
                            await db.Set<BasketLine>().Where(l => l.BasketId == basketId && l.ProductId == line.ProductId)
                                .ExecuteUpdateAsync(s => s.SetProperty(l => l.Quantity, total), token);
                        }
                        else db.Add(new BasketLine { BasketId = basketId, ProductId = line.ProductId, Quantity = Math.Min(line.Quantity, BasketLineInput.Max) });
                    }
                    await db.SaveChangesAsync(token);

                    // A code or voucher on the guest basket comes along only when this basket has none of its own (and a code must suit this customer).
                    var mine = await db.Set<Basket>().AsNoTracking().Where(b => b.Id == basketId).Select(b => new { b.PromotionCode, b.VoucherId }).FirstAsync(token);
                    var theirs = await db.Set<Basket>().AsNoTracking().Where(b => b.Id == fromBasketId).Select(b => new { b.PromotionCode, b.VoucherId }).FirstAsync(token);
                    if (mine.PromotionCode is null && theirs.PromotionCode is { } code)
                    {
                        var promo = await db.Set<Promotion>().AsNoTracking().FirstOrDefaultAsync(p => p.Code == code, token);
                        if (PromotionRules.Problem(promo, decimal.MaxValue, DateTimeOffset.UtcNow, await PromotionEligibility.Async(db, promo, customerId, token)) is null)
                            await db.Set<Basket>().Where(b => b.Id == basketId).ExecuteUpdateAsync(s => s.SetProperty(b => b.PromotionCode, code), token);
                    }
                    if (mine.VoucherId is null && theirs.VoucherId is { } voucherId)
                        await db.Set<Basket>().Where(b => b.Id == basketId).ExecuteUpdateAsync(s => s.SetProperty(b => b.VoucherId, (Guid?)voucherId), token);

                    await db.Set<Basket>().Where(b => b.Id == fromBasketId).ExecuteDeleteAsync(token); // its lines go with it
                    return true;
                },
                async token => !await db.Set<Basket>().AsNoTracking().AnyAsync(b => b.Id == fromBasketId, token),
                ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceConflictException("The baskets could not be merged because one of them changed at the same moment. Please try again.");
        }
        return merged ? await GetAsync(basketId, ct) : null;
    }
}
