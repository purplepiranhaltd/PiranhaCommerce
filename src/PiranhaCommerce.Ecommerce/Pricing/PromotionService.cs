using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class PromotionService(PiranhaCommerceDbContext db) : IPromotionService
{
    public async Task<IReadOnlyList<PromotionDto>> ListAsync(CancellationToken ct = default)
        => await ToDtosAsync(await db.Set<Promotion>().AsNoTracking().OrderBy(p => p.Code).ToListAsync(ct), ct);

    public async Task<PromotionDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var p = await db.Set<Promotion>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return p is null ? null : (await ToDtosAsync([p], ct))[0];
    }

    public async Task<PromotionDto> CreateAsync(PromotionInput input, CancellationToken ct = default)
    {
        Validate(input);
        await CheckGroupAsync(input, ct);
        var p = new Promotion { Code = PromotionRules.Normalize(input.Code) };
        Apply(p, input);
        db.Add(p);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceValidationException(nameof(PromotionInput.Code), "That code already exists.");
        }
        return (await GetAsync(p.Id, ct))!;
    }

    public async Task<PromotionDto?> UpdateAsync(Guid id, PromotionInput input, CancellationToken ct = default)
    {
        Validate(input);
        await CheckGroupAsync(input, ct);
        var p = await db.Set<Promotion>().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return null;
        if (PromotionRules.Normalize(input.Code) != p.Code)
            throw new PiranhaCommerceValidationException(nameof(PromotionInput.Code), "A code cannot be changed. Create a new promotion instead.");
        Apply(p, input);
        p.UpdatedUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (await GetAsync(p.Id, ct))!;
    }

    private async Task CheckGroupAsync(PromotionInput input, CancellationToken ct)
    {
        if (input.CustomerGroupId is { } g && !await db.Set<PiranhaCommerce.Customers.CustomerGroup>().AnyAsync(x => x.Id == g, ct))
            throw new PiranhaCommerceValidationException(nameof(PromotionInput.CustomerGroupId), "That customer group does not exist.");
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        => await db.DeleteTrackedAsync<Promotion>(p => p.Id == id, ct) > 0;

    private static void Validate(PromotionInput input)
    {
        ModelValidator.ValidateOrThrow(input);
        if (input.Kind == PromotionKind.Percent && input.Value > 100)
            throw new PiranhaCommerceValidationException(nameof(PromotionInput.Value), "A percentage cannot be more than 100.");
        if (input.StartsUtc is { } s && input.EndsUtc is { } e && e <= s)
            throw new PiranhaCommerceValidationException(nameof(PromotionInput.EndsUtc), "The end must be after the start.");
    }

    private static void Apply(Promotion p, PromotionInput i)
    {
        p.Name = string.IsNullOrWhiteSpace(i.Name) ? null : i.Name.Trim();
        p.Kind = i.Kind; p.Value = i.Value; p.MinSubtotal = i.MinSubtotal;
        p.StartsUtc = i.StartsUtc; p.EndsUtc = i.EndsUtc; p.MaxRedemptions = i.MaxRedemptions; p.Active = i.Active; p.CustomerGroupId = i.CustomerGroupId;
    }

    private async Task<IReadOnlyList<PromotionDto>> ToDtosAsync(IReadOnlyList<Promotion> rows, CancellationToken ct)
    {
        var groupIds = rows.Where(p => p.CustomerGroupId != null).Select(p => p.CustomerGroupId!.Value).Distinct().ToList();
        var names = groupIds.Count == 0 ? [] : await db.Set<PiranhaCommerce.Customers.CustomerGroup>().AsNoTracking().Where(g => groupIds.Contains(g.Id)).ToDictionaryAsync(g => g.Id, g => g.Name, ct);
        return rows.Select(p => new PromotionDto(p.Id, p.Code, p.Name, p.Kind, p.Value, p.MinSubtotal, p.StartsUtc, p.EndsUtc, p.MaxRedemptions, p.Redeemed, p.Active,
            p.CustomerGroupId, p.CustomerGroupId is { } g ? names.GetValueOrDefault(g) : null)).ToList();
    }
}
