using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Catalog;

internal sealed class StockTransferService(PiranhaCommerceDbContext db, IStockService stock, IStaffLocationService staff, IOptions<StockOptions> options) : IStockTransferService
{
    private const int MaxLines = 200;

    private async Task<List<StockTransferDto>> ToDtosAsync(IQueryable<StockTransfer> query, CancellationToken ct)
    {
        var rows = await query.AsNoTracking().Include(t => t.Lines).ToListAsync(ct);
        var codes = await db.Set<StockLocation>().AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.Code, ct);
        return rows.Select(t => new StockTransferDto(
            t.Id, t.Number, StockTransferNumbers.Format(t.Number), t.FromLocationId, codes.GetValueOrDefault(t.FromLocationId, "?"), t.ToLocationId, codes.GetValueOrDefault(t.ToLocationId, "?"),
            t.Status, t.Note, t.SentUtc, t.SentBy, t.ReceivedUtc, t.ReceivedBy, t.CancelledUtc, t.CancelledBy, t.HasDiscrepancy,
            t.Lines.OrderBy(l => l.ProductName).Select(l => new StockTransferLineDto(l.ProductId, l.ProductName, l.Sku, l.QuantitySent, l.QuantityReceived)).ToList())).ToList();
    }

    public async Task<PagedResult<StockTransferDto>> ListAsync(int? page, int? pageSize, StockTransferStatus? status, Guid? locationId, bool? discrepancies, CancellationToken ct = default)
    {
        var (p, size) = Paging.Normalize(page, pageSize);
        var query = db.Set<StockTransfer>().AsNoTracking().AsQueryable();
        if (status is { } s) query = query.Where(t => t.Status == s);
        if (locationId is { } loc) query = query.Where(t => t.FromLocationId == loc || t.ToLocationId == loc);
        if (discrepancies == true) query = query.Where(t => t.HasDiscrepancy);
        var total = await query.CountAsync(ct);
        // Outstanding ones oldest first would hide new work; newest first is what a person scanning the list expects.
        var items = await ToDtosAsync(query.OrderByDescending(t => t.Number).Skip((p - 1) * size).Take(size), ct);
        return new PagedResult<StockTransferDto>(items, p, size, total);
    }

    public async Task<StockTransferDto?> GetAsync(Guid id, CancellationToken ct = default) =>
        (await ToDtosAsync(db.Set<StockTransfer>().Where(t => t.Id == id), ct)).FirstOrDefault();

    public async Task<IReadOnlyList<InTransitDto>> ListInTransitAsync(CancellationToken ct = default)
    {
        var rows = await (from l in db.Set<StockTransferLine>().AsNoTracking()
                          join t in db.Set<StockTransfer>().AsNoTracking() on l.TransferId equals t.Id
                          where t.Status == StockTransferStatus.InTransit
                          select new { l.ProductId, l.ProductName, l.Sku, t.FromLocationId, t.ToLocationId, l.QuantitySent }).ToListAsync(ct);
        var codes = await db.Set<StockLocation>().AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.Code, ct);
        return rows.GroupBy(r => new { r.ProductId, r.FromLocationId, r.ToLocationId })
            .Select(g => new InTransitDto(g.Key.ProductId, g.First().ProductName, g.First().Sku, g.Key.FromLocationId, codes.GetValueOrDefault(g.Key.FromLocationId, "?"),
                g.Key.ToLocationId, codes.GetValueOrDefault(g.Key.ToLocationId, "?"), g.Sum(x => x.QuantitySent)))
            .OrderBy(x => x.ProductName).ThenBy(x => x.FromCode).ThenBy(x => x.ToCode).ToList();
    }

    public Task<int> InTransitCountAsync(CancellationToken ct = default) =>
        db.Set<StockTransfer>().AsNoTracking().CountAsync(t => t.Status == StockTransferStatus.InTransit, ct);

    private static void CheckQuantity(decimal q, string field, bool allowZero)
    {
        if (q < 0 || (!allowZero && q == 0)) throw new PiranhaCommerceValidationException(field, allowZero ? "A quantity cannot be negative." : "A quantity must be above zero.");
        if (decimal.Round(q, 4) != q) throw new PiranhaCommerceValidationException(field, "A quantity can have at most 4 decimal places.");
        if (q > StockAdjustmentInput.MaxMagnitude) throw new PiranhaCommerceValidationException(field, "That quantity is too large.");
    }

    private async Task RequireAtAsync(StockActor actor, Guid locationId, string code, string what, CancellationToken ct)
    {
        if (!await staff.CanActAtAsync(actor.UserId, locationId, Permissions.StockTransfer, ct))
            throw new PiranhaCommerceForbiddenException($"You are not assigned to {code}, so you cannot {what}.");
    }

    public async Task<StockTransferDto> SendAsync(StockTransferInput input, StockActor actor, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (input.FromLocationId == input.ToLocationId) throw new PiranhaCommerceValidationException(nameof(StockTransferInput.ToLocationId), "A transfer needs two different locations.");
        if (input.Lines.Count == 0) throw new PiranhaCommerceValidationException(nameof(StockTransferInput.Lines), "Add at least one product.");
        if (input.Lines.Count > MaxLines) throw new PiranhaCommerceValidationException(nameof(StockTransferInput.Lines), $"A transfer can have at most {MaxLines} lines.");
        if (input.Lines.Select(l => l.ProductId).Distinct().Count() != input.Lines.Count) throw new PiranhaCommerceValidationException(nameof(StockTransferInput.Lines), "A product can appear once.");
        foreach (var l in input.Lines) CheckQuantity(l.Quantity, nameof(StockTransferInput.Lines), allowZero: false);

        var locations = await db.Set<StockLocation>().AsNoTracking().Where(l => l.Id == input.FromLocationId || l.Id == input.ToLocationId).ToListAsync(ct);
        var from = locations.FirstOrDefault(l => l.Id == input.FromLocationId) ?? throw new PiranhaCommerceValidationException(nameof(StockTransferInput.FromLocationId), "That location does not exist.");
        var to = locations.FirstOrDefault(l => l.Id == input.ToLocationId) ?? throw new PiranhaCommerceValidationException(nameof(StockTransferInput.ToLocationId), "That location does not exist.");
        if (!from.Active) throw new PiranhaCommerceValidationException(nameof(StockTransferInput.FromLocationId), "That location is not active.");
        if (!to.Active) throw new PiranhaCommerceValidationException(nameof(StockTransferInput.ToLocationId), "That location is not active.");
        if (!from.HoldsStock) throw new PiranhaCommerceValidationException(nameof(StockTransferInput.FromLocationId), "That location does not hold stock.");
        if (!to.HoldsStock) throw new PiranhaCommerceValidationException(nameof(StockTransferInput.ToLocationId), "That location does not hold stock.");
        await RequireAtAsync(actor, from.Id, from.Code, "send stock from it", ct);

        var ids = input.Lines.Select(l => l.ProductId).ToList();
        var products = await db.Set<Product>().AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name, p.Sku }).ToDictionaryAsync(p => p.Id, ct);
        if (products.Count != ids.Count) throw new PiranhaCommerceValidationException(nameof(StockTransferInput.Lines), "One of those products does not exist.");

        await stock.EnsureLevelsAsync(ids, from.Id, ct); // before the transaction: a failed insert would abort a PostgreSQL one
        var transferId = Guid.NewGuid();
        var strategy = db.Database.CreateExecutionStrategy();
        try
        {
            await strategy.ExecuteInTransactionAsync(async token =>
            {
                db.ChangeTracker.Clear();
                await db.Set<StockTransferCounter>().Where(c => c.Id == 1).ExecuteUpdateAsync(s => s.SetProperty(c => c.LastNumber, c => c.LastNumber + 1), token);
                var number = await db.Set<StockTransferCounter>().AsNoTracking().Where(c => c.Id == 1).Select(c => c.LastNumber).FirstAsync(token);

                db.Add(new StockTransfer
                {
                    Id = transferId, Number = number, FromLocationId = from.Id, ToLocationId = to.Id, Status = StockTransferStatus.InTransit,
                    Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), SentUtc = DateTimeOffset.UtcNow, SentBy = actor.Name, SentByUserId = actor.UserId,
                    Lines = input.Lines.Select(l => new StockTransferLine
                    {
                        TransferId = transferId, ProductId = l.ProductId, ProductName = products[l.ProductId].Name, Sku = products[l.ProductId].Sku, QuantitySent = l.Quantity,
                    }).ToList(),
                });
                // The stock leaves in the same transaction. Short stock throws and rolls the whole transfer back.
                var reference = StockTransferNumbers.Format(number);
                await stock.ApplyInTransactionAsync(
                    input.Lines.Select(l => new StockChange(l.ProductId, -l.Quantity, "Transfer sent", reference, $"\"{products[l.ProductId].Name}\"")).ToList(),
                    from.Id, allowNegative: false, actor.Name, token);
                await db.SaveChangesAsync(token);
                return true;
            }, async token => await db.Set<StockTransfer>().AsNoTracking().AnyAsync(t => t.Id == transferId, token), ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceConflictException("The transfer could not be sent. Please try again.");
        }
        return (await GetAsync(transferId, ct))!;
    }

    public async Task<StockTransferDto?> ReceiveAsync(Guid id, StockTransferReceiveInput input, StockActor actor, CancellationToken ct = default)
    {
        var current = await db.Set<StockTransfer>().AsNoTracking().Include(t => t.Lines).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (current is null) return null;
        if (current.Status != StockTransferStatus.InTransit) throw new PiranhaCommerceConflictException($"This transfer is {current.Status.ToString().ToLowerInvariant()}, so it cannot be received.");

        var to = await db.Set<StockLocation>().AsNoTracking().FirstAsync(l => l.Id == current.ToLocationId, ct);
        await RequireAtAsync(actor, to.Id, to.Code, "receive stock there", ct);
        if (!options.Value.AllowSameUserToReceive && actor.UserId is { } me && current.SentByUserId == me)
            throw new PiranhaCommerceForbiddenException("A transfer has to be received by someone other than the person who sent it.");

        // What arrived: by default all of it. Lines named in the input override that; naming a product that is not on the transfer is an error.
        var received = current.Lines.ToDictionary(l => l.ProductId, l => l.QuantitySent);
        foreach (var l in input.Lines ?? [])
        {
            if (!received.ContainsKey(l.ProductId)) throw new PiranhaCommerceValidationException(nameof(StockTransferReceiveInput.Lines), "That product is not on this transfer.");
            CheckQuantity(l.Quantity, nameof(StockTransferReceiveInput.Lines), allowZero: true);
            received[l.ProductId] = l.Quantity;
        }
        if ((input.Lines ?? []).Select(l => l.ProductId).Distinct().Count() != (input.Lines ?? []).Count) throw new PiranhaCommerceValidationException(nameof(StockTransferReceiveInput.Lines), "A product can appear once.");
        var discrepancy = current.Lines.Any(l => received[l.ProductId] != l.QuantitySent);

        await stock.EnsureLevelsAsync(current.Lines.Select(l => l.ProductId), to.Id, ct);
        var strategy = db.Database.CreateExecutionStrategy();
        try
        {
            await strategy.ExecuteInTransactionAsync(async token =>
            {
                db.ChangeTracker.Clear();
                var now = DateTimeOffset.UtcNow;
                // Only one caller can take it out of "in transit": a second receive (or a cancel) at the same moment changes nothing and must not add stock.
                var moved = await db.Set<StockTransfer>().Where(t => t.Id == id && t.Status == StockTransferStatus.InTransit)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, StockTransferStatus.Received).SetProperty(t => t.ReceivedUtc, (DateTimeOffset?)now)
                        .SetProperty(t => t.ReceivedBy, actor.Name).SetProperty(t => t.ReceivedByUserId, actor.UserId).SetProperty(t => t.HasDiscrepancy, discrepancy), token);
                if (moved == 0) throw new PiranhaCommerceConflictException("This transfer was changed by someone else. Reload it and try again.");

                foreach (var l in current.Lines)
                {
                    var q = received[l.ProductId];
                    await db.Set<StockTransferLine>().Where(x => x.TransferId == id && x.ProductId == l.ProductId)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.QuantityReceived, (decimal?)q), token);
                }
                var reference = StockTransferNumbers.Format(current.Number);
                var arrivals = current.Lines.Where(l => received[l.ProductId] > 0)
                    .Select(l => new StockChange(l.ProductId, received[l.ProductId], "Transfer received", reference, $"\"{l.ProductName}\"")).ToList();
                if (arrivals.Count > 0)
                {
                    await stock.ApplyInTransactionAsync(arrivals, to.Id, allowNegative: true, actor.Name, token);
                    await db.SaveChangesAsync(token);
                }
                return true;
            }, async token => await db.Set<StockTransfer>().AsNoTracking().AnyAsync(t => t.Id == id && t.Status == StockTransferStatus.Received, token), ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceConflictException("The transfer could not be received. Please try again.");
        }
        return await GetAsync(id, ct);
    }

    public async Task<StockTransferDto?> CancelAsync(Guid id, StockActor actor, CancellationToken ct = default)
    {
        var current = await db.Set<StockTransfer>().AsNoTracking().Include(t => t.Lines).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (current is null) return null;
        if (current.Status != StockTransferStatus.InTransit) throw new PiranhaCommerceConflictException($"This transfer is {current.Status.ToString().ToLowerInvariant()}, so it cannot be cancelled.");

        var locations = await db.Set<StockLocation>().AsNoTracking().Where(l => l.Id == current.FromLocationId || l.Id == current.ToLocationId).ToListAsync(ct);
        var from = locations.First(l => l.Id == current.FromLocationId);
        var to = locations.First(l => l.Id == current.ToLocationId);
        if (!await staff.CanActAtAsync(actor.UserId, from.Id, Permissions.StockTransfer, ct) && !await staff.CanActAtAsync(actor.UserId, to.Id, Permissions.StockTransfer, ct))
            throw new PiranhaCommerceForbiddenException($"You are not assigned to {from.Code} or {to.Code}, so you cannot cancel this transfer.");

        await stock.EnsureLevelsAsync(current.Lines.Select(l => l.ProductId), from.Id, ct);
        var strategy = db.Database.CreateExecutionStrategy();
        try
        {
            await strategy.ExecuteInTransactionAsync(async token =>
            {
                db.ChangeTracker.Clear();
                var now = DateTimeOffset.UtcNow;
                var moved = await db.Set<StockTransfer>().Where(t => t.Id == id && t.Status == StockTransferStatus.InTransit)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, StockTransferStatus.Cancelled).SetProperty(t => t.CancelledUtc, (DateTimeOffset?)now)
                        .SetProperty(t => t.CancelledBy, actor.Name), token);
                if (moved == 0) throw new PiranhaCommerceConflictException("This transfer was changed by someone else. Reload it and try again.");
                var reference = StockTransferNumbers.Format(current.Number);
                await stock.ApplyInTransactionAsync(
                    current.Lines.Select(l => new StockChange(l.ProductId, l.QuantitySent, "Transfer cancelled", reference, $"\"{l.ProductName}\"")).ToList(),
                    from.Id, allowNegative: true, actor.Name, token);
                await db.SaveChangesAsync(token);
                return true;
            }, async token => await db.Set<StockTransfer>().AsNoTracking().AnyAsync(t => t.Id == id && t.Status == StockTransferStatus.Cancelled, token), ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceConflictException("The transfer could not be cancelled. Please try again.");
        }
        return await GetAsync(id, ct);
    }
}
