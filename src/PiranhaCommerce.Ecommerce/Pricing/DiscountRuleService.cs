using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class DiscountRuleService(PiranhaCommerceDbContext db) : IDiscountRuleService
{
    public async Task<IReadOnlyList<DiscountRuleDto>> ListAsync(CancellationToken ct = default)
    {
        var rules = await db.Set<DiscountRule>().AsNoTracking().OrderBy(r => r.Priority).ThenBy(r => r.Name).ThenBy(r => r.Id).ToListAsync(ct);
        return await ToDtosAsync(rules, ct);
    }

    public async Task<DiscountRuleDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var rule = await db.Set<DiscountRule>().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
        return rule is null ? null : (await ToDtosAsync([rule], ct))[0];
    }

    public async Task<DiscountRuleDto> CreateAsync(DiscountRuleInput input, CancellationToken ct = default)
    {
        await CheckAsync(input, null, ct);
        var rule = new DiscountRule { Name = input.Name.Trim() };
        Apply(rule, input);
        await SaveAsync(rule, input, isNew: true, ct);
        return (await GetAsync(rule.Id, ct))!;
    }

    public async Task<DiscountRuleDto?> UpdateAsync(Guid id, DiscountRuleInput input, CancellationToken ct = default)
    {
        if (!await db.Set<DiscountRule>().AnyAsync(r => r.Id == id, ct)) return null;
        await CheckAsync(input, id, ct);
        var strategy = db.Database.CreateExecutionStrategy();
        var found = await strategy.ExecuteInTransactionAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                var rule = await db.Set<DiscountRule>().FirstOrDefaultAsync(r => r.Id == id, token);
                if (rule is null) return false;
                rule.Name = input.Name.Trim();
                Apply(rule, input);
                await db.DeleteTrackedAsync<DiscountRuleProduct>(t => t.RuleId == id, token);
                await db.DeleteTrackedAsync<DiscountRuleCategory>(t => t.RuleId == id, token);
                AddTargets(id, input);
                await db.SaveChangesAsync(token);
                return true;
            },
            async token => true,
            ct);
        return found ? await GetAsync(id, ct) : null;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) => await db.DeleteTrackedAsync<DiscountRule>(r => r.Id == id, ct) > 0;

    private static void Apply(DiscountRule r, DiscountRuleInput i)
    {
        r.Name = i.Name.Trim();
        r.Code = string.IsNullOrWhiteSpace(i.Code) ? null : PromotionRules.Normalize(i.Code);
        r.Kind = i.Kind;
        r.Value = i.Kind == DiscountKind.FreeShipping ? 0m : i.Value;
        r.BuyQuantity = i.Kind == DiscountKind.BuyXGetY ? i.BuyQuantity : null;
        r.GetQuantity = i.Kind == DiscountKind.BuyXGetY ? i.GetQuantity : null;
        r.AllProducts = i.AllProducts;
        r.MinSubtotal = i.MinSubtotal;
        r.StartsUtc = i.StartsUtc;
        r.EndsUtc = i.EndsUtc;
        r.Priority = i.Priority;
        r.Stacking = i.Stacking;
        r.MaxRedemptions = i.MaxRedemptions;
        r.MaxPerCustomer = i.MaxPerCustomer;
        r.CustomerGroupId = i.CustomerGroupId;
        r.Active = i.Active;
    }

    private void AddTargets(Guid id, DiscountRuleInput input)
    {
        foreach (var p in input.ProductIds.Distinct()) db.Add(new DiscountRuleProduct { RuleId = id, ProductId = p });
        foreach (var c in input.CategoryIds.Distinct()) db.Add(new DiscountRuleCategory { RuleId = id, CategoryId = c });
    }

    private async Task SaveAsync(DiscountRule rule, DiscountRuleInput input, bool isNew, CancellationToken ct)
    {
        if (isNew) db.Add(rule);
        AddTargets(rule.Id, input);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceValidationException(nameof(DiscountRuleInput.Code), "That code is already in use.");
        }
    }

    private async Task CheckAsync(DiscountRuleInput input, Guid? existingId, CancellationToken ct)
    {
        ModelValidator.ValidateOrThrow(input);
        if (!string.IsNullOrWhiteSpace(input.Code))
        {
            var code = PromotionRules.Normalize(input.Code);
            if (await db.Set<Promotion>().AnyAsync(p => p.Code == code, ct) || await db.Set<DiscountRule>().AnyAsync(r => r.Code == code && r.Id != existingId, ct))
                throw new PiranhaCommerceValidationException(nameof(DiscountRuleInput.Code), "That code is already in use.");
        }
        var products = input.ProductIds.Distinct().ToList();
        if (products.Count > 0 && await db.Set<Product>().CountAsync(p => products.Contains(p.Id), ct) != products.Count)
            throw new PiranhaCommerceValidationException(nameof(DiscountRuleInput.ProductIds), "One of the products does not exist.");
        var categories = input.CategoryIds.Distinct().ToList();
        if (categories.Count > 0 && await db.Set<Category>().CountAsync(c => categories.Contains(c.Id), ct) != categories.Count)
            throw new PiranhaCommerceValidationException(nameof(DiscountRuleInput.CategoryIds), "One of the categories does not exist.");
        if (input.CustomerGroupId is { } g && !await db.Set<CustomerGroup>().AnyAsync(x => x.Id == g, ct))
            throw new PiranhaCommerceValidationException(nameof(DiscountRuleInput.CustomerGroupId), "That customer group does not exist.");
    }

    private async Task<IReadOnlyList<DiscountRuleDto>> ToDtosAsync(IReadOnlyList<DiscountRule> rules, CancellationToken ct)
    {
        var ids = rules.Select(r => r.Id).ToList();
        var productLinks = await db.Set<DiscountRuleProduct>().AsNoTracking().Where(t => ids.Contains(t.RuleId)).ToListAsync(ct);
        var categoryLinks = await db.Set<DiscountRuleCategory>().AsNoTracking().Where(t => ids.Contains(t.RuleId)).ToListAsync(ct);
        var productIds = productLinks.Select(t => t.ProductId).Distinct().ToList();
        var products = await db.Set<Product>().AsNoTracking().Where(p => productIds.Contains(p.Id)).Select(p => new { p.Id, p.Name, p.Sku }).ToDictionaryAsync(p => p.Id, ct);
        var categoryIds = categoryLinks.Select(t => t.CategoryId).Distinct().ToList();
        var categories = await db.Set<Category>().AsNoTracking().Where(c => categoryIds.Contains(c.Id)).Select(c => new { c.Id, c.Name }).ToDictionaryAsync(c => c.Id, ct);
        var groupIds = rules.Where(r => r.CustomerGroupId != null).Select(r => r.CustomerGroupId!.Value).Distinct().ToList();
        var groups = await db.Set<CustomerGroup>().AsNoTracking().Where(g => groupIds.Contains(g.Id)).ToDictionaryAsync(g => g.Id, g => g.Name, ct);
        return rules.Select(r => new DiscountRuleDto(r.Id, r.Name, r.Code, r.Kind, r.Value, r.BuyQuantity, r.GetQuantity, r.AllProducts,
            productLinks.Where(t => t.RuleId == r.Id).Select(t => products.GetValueOrDefault(t.ProductId)).Where(p => p is not null).Select(p => new DiscountTargetDto(p!.Id, p.Name, p.Sku)).OrderBy(p => p.Name).ToList(),
            categoryLinks.Where(t => t.RuleId == r.Id).Select(t => categories.GetValueOrDefault(t.CategoryId)).Where(c => c is not null).Select(c => new DiscountTargetDto(c!.Id, c.Name)).OrderBy(c => c.Name).ToList(),
            r.MinSubtotal, r.StartsUtc, r.EndsUtc, r.Priority, r.Stacking, r.MaxRedemptions, r.Redeemed, r.MaxPerCustomer, r.CustomerGroupId,
            r.CustomerGroupId is { } g ? groups.GetValueOrDefault(g) : null, r.Active)).ToList();
    }
}
