using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class TaxClassService(PiranhaCommerceDbContext db, IEnumerable<ITaxClassUsage> usages) : ITaxClassService
{
    public async Task<IReadOnlyList<TaxClassDto>> ListClassesAsync(CancellationToken ct = default)
        => await db.Set<TaxClass>().AsNoTracking().OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name).ThenBy(c => c.Id)
            .Select(c => new TaxClassDto(c.Id, c.Name, c.IsDefault)).ToListAsync(ct);

    public async Task<TaxClassDto> CreateClassAsync(TaxClassInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var c = new TaxClass { Name = input.Name.Trim(), IsDefault = false };
        db.Add(c);
        await SaveClassAsync(ct);
        if (input.IsDefault) await MakeDefaultAsync(c.Id, ct);
        return new TaxClassDto(c.Id, c.Name, input.IsDefault);
    }

    public async Task<TaxClassDto?> UpdateClassAsync(Guid id, TaxClassInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var c = await db.Set<TaxClass>().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return null;
        if (c.IsDefault && !input.IsDefault)
            throw new PiranhaCommerceConflictException("A store always has a default tax class. Make another class the default instead.");
        c.Name = input.Name.Trim();
        c.UpdatedUtc = DateTimeOffset.UtcNow;
        await SaveClassAsync(ct);
        if (input.IsDefault && !c.IsDefault) await MakeDefaultAsync(id, ct);
        return new TaxClassDto(c.Id, c.Name, input.IsDefault || c.IsDefault);
    }

    public async Task<bool> DeleteClassAsync(Guid id, CancellationToken ct = default)
    {
        var c = await db.Set<TaxClass>().AsNoTracking().Where(x => x.Id == id).Select(x => new { x.IsDefault }).FirstOrDefaultAsync(ct);
        if (c is null) return false;
        if (c.IsDefault) throw new PiranhaCommerceConflictException("The default tax class cannot be deleted. Make another class the default first.");
        var used = await db.Set<ProductListing>().AnyAsync(l => l.TaxClassId == id, ct);
        foreach (var usage in usages) used = used || await usage.IsUsedAsync(id, ct);
        if (used)
            throw new PiranhaCommerceConflictException("This tax class is still used by tax rules or products. Remove or move them first.");
        try { return await db.DeleteTrackedAsync<TaxClass>(x => x.Id == id, ct) > 0; }
        catch (DbUpdateException) { throw new PiranhaCommerceConflictException("This tax class is still used by tax rules or products. Remove or move them first."); }
    }

    /// <summary>Atomic: afterwards exactly this class is the default.</summary>
    private async Task MakeDefaultAsync(Guid id, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteInTransactionAsync(
            async token =>
            {
                await db.UpdateTrackedAsync<TaxClass>(c => c.Id != id && c.IsDefault, c => c.IsDefault = false, token);
                await db.UpdateTrackedAsync<TaxClass>(c => c.Id == id, c => c.IsDefault = true, token);
                return true;
            },
            async token => await db.Set<TaxClass>().AsNoTracking().AnyAsync(c => c.Id == id && c.IsDefault, token),
            ct);
    }

    private async Task SaveClassAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceValidationException(nameof(TaxClassInput.Name), "A tax class with that name already exists.");
        }
    }
}
