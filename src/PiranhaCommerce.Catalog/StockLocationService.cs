using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog;

public interface IStockLocationService
{
    Task<IReadOnlyList<StockLocationDto>> ListAsync(CancellationToken ct = default);
    Task<StockLocationDto?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Adds a location inside another (the root when none is named). A duplicate code (case-insensitive) is a
    /// <see cref="PiranhaCommerceConflictException"/>.
    /// </summary>
    [RequiresPermission(Permissions.StockAdjust)] // and held at every location
    Task<StockLocationDto> CreateAsync(StockLocationInput input, CancellationToken ct = default);

    /// <summary>
    /// Renames, moves, (de)activates, or says whether it holds stock; the code never changes. The root cannot be moved or deactivated, a
    /// location cannot go inside itself, an active one cannot sit inside an inactive one, and stock holding cannot be turned off while it
    /// still has stock or a transfer on the way. Null when not found.
    /// </summary>
    [RequiresPermission(Permissions.StockAdjust)]
    Task<StockLocationDto?> UpdateAsync(Guid id, StockLocationInput input, CancellationToken ct = default);
}

internal sealed class StockLocationService(
    PiranhaCommerceDbContext db, IEnumerable<IStockLocationGuard> guards, StaffCaller caller, StaffPermissionService permissions) : IStockLocationService
{
    public async Task<IReadOnlyList<StockLocationDto>> ListAsync(CancellationToken ct = default)
        => (await db.Set<StockLocation>().AsNoTracking().OrderBy(l => l.Code).ToListAsync(ct)).Select(ToDto).ToList();

    public async Task<StockLocationDto?> GetAsync(Guid id, CancellationToken ct = default)
        => await db.Set<StockLocation>().AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, ct) is { } l ? ToDto(l) : null;

    public async Task<StockLocationDto> CreateAsync(StockLocationInput input, CancellationToken ct = default)
    {
        await EnsureMayChangeTreeAsync(ct);
        ModelValidator.ValidateOrThrow(input);
        var code = input.Code.Trim().ToUpperInvariant();
        if (await db.Set<StockLocation>().AnyAsync(l => l.Code == code, ct))
            throw new PiranhaCommerceConflictException($"A stock location with code '{code}' already exists.");

        var parent = await ParentAsync(input.ParentId ?? StockLocations.DefaultId, ct);
        if (input.Active && !parent.Active) throw ParentInactive(parent);

        var entity = new StockLocation { Code = code, Name = input.Name.Trim(), Active = input.Active, ParentId = parent.Id, HoldsStock = input.HoldsStock ?? true, Postcode = PostcodeOf(input) };
        db.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear(); // lost a race on the unique code
            throw new PiranhaCommerceConflictException($"A stock location with code '{code}' already exists.");
        }
        permissions.Invalidate(); // a role passed down from above now covers this one too
        return ToDto(entity);
    }

    public async Task<StockLocationDto?> UpdateAsync(Guid id, StockLocationInput input, CancellationToken ct = default)
    {
        await EnsureMayChangeTreeAsync(ct);
        var entity = await db.Set<StockLocation>().FirstOrDefaultAsync(l => l.Id == id, ct);
        if (entity is null) return null;
        ModelValidator.ValidateOrThrow(input);
        var isRoot = id == StockLocations.DefaultId;
        if (isRoot && !input.Active)
            throw new PiranhaCommerceValidationException(nameof(StockLocationInput.Active), "The default location cannot be deactivated.");
        if (isRoot && input.ParentId is not null)
            throw new PiranhaCommerceValidationException(nameof(StockLocationInput.ParentId), "The default location is the top of the tree and cannot be moved inside another.");

        var all = await ListAsync(ct);
        Guid? parentId = isRoot ? null : input.ParentId ?? entity.ParentId ?? StockLocations.DefaultId;
        if (parentId is { } chosen)
        {
            if (StockLocationTree.SelfAndBelow(all, id).Contains(chosen))
                throw new PiranhaCommerceValidationException(nameof(StockLocationInput.ParentId), "A location cannot go inside itself or something that is inside it.");
            var parent = await ParentAsync(chosen, ct);
            if (input.Active && !parent.Active) throw ParentInactive(parent);
        }

        var holdsStock = input.HoldsStock ?? entity.HoldsStock;
        if (entity.Active && !input.Active)
        {
            if (all.Any(l => l.ParentId == id && l.Active))
                throw new PiranhaCommerceValidationException(nameof(StockLocationInput.Active), "Deactivate or move the locations inside this one first.");
            await EnsureNotNeededAsync(id, nameof(StockLocationInput.Active), ct);
        }
        if (entity.HoldsStock && !holdsStock)
        {
            if (await db.Set<StockLevel>().AnyAsync(l => l.LocationId == id && l.Quantity != 0, ct))
                throw new PiranhaCommerceValidationException(nameof(StockLocationInput.HoldsStock), "There is still stock here. Move it or adjust it to zero first.");
            if (await db.Set<StockTransfer>().AnyAsync(t => t.Status == StockTransferStatus.InTransit && (t.FromLocationId == id || t.ToLocationId == id), ct))
                throw new PiranhaCommerceValidationException(nameof(StockLocationInput.HoldsStock), "A transfer to or from here is still on the way. Receive or cancel it first.");
            await EnsureNotNeededAsync(id, nameof(StockLocationInput.HoldsStock), ct);
        }

        entity.Name = input.Name.Trim();
        entity.Active = input.Active;
        entity.ParentId = parentId;
        entity.HoldsStock = holdsStock;
        if (input.Postcode is not null) entity.Postcode = PostcodeOf(input);
        await db.SaveChangesAsync(ct);
        permissions.Invalidate();
        return ToDto(entity);
    }

    // Empty means none. Anything else must look like a UK postcode, so a typo is caught here and not quietly ignored later.
    private static string? PostcodeOf(StockLocationInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Postcode)) return null;
        return UkPostcode.Normalise(input.Postcode)
            ?? throw new PiranhaCommerceValidationException(nameof(StockLocationInput.Postcode), "That does not look like a UK postcode, such as NR1 3QN.");
    }

    // Moving a location changes which passed-down roles reach it, so someone limited to part of the business could otherwise help themselves.
    private async Task EnsureMayChangeTreeAsync(CancellationToken ct)
    {
        if (caller.UserId is { } who && !(await permissions.ForUserAsync(who, ct)).HasEverywhere(Permissions.StockAdjust))
            throw new PiranhaCommerceForbiddenException("Changing the locations needs permission to adjust stock at every location.");
    }

    private async Task<StockLocation> ParentAsync(Guid id, CancellationToken ct) =>
        await db.Set<StockLocation>().AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, ct)
        ?? throw new PiranhaCommerceValidationException(nameof(StockLocationInput.ParentId), "That location does not exist.");

    private static PiranhaCommerceValidationException ParentInactive(StockLocation parent) =>
        new(nameof(StockLocationInput.ParentId), $"{parent.Name} is not active, so nothing inside it can be.");

    private async Task EnsureNotNeededAsync(Guid id, string field, CancellationToken ct)
    {
        foreach (var guard in guards)
            if (await guard.WhyNeededAsync(id, ct) is { } why) throw new PiranhaCommerceValidationException(field, why);
    }

    private static StockLocationDto ToDto(StockLocation l)
    {
        var isRoot = l.Id == StockLocations.DefaultId;
        return new(l.Id, l.Code, l.Name, l.Active, isRoot, isRoot ? null : l.ParentId ?? StockLocations.DefaultId, l.HoldsStock, l.Postcode);
    }
}
