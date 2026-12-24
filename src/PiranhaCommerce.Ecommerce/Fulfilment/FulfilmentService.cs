using PiranhaCommerce.Core.Events;
using PiranhaCommerce.Core.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

internal sealed class FulfilmentService(
    PiranhaCommerceDbContext db, IStockService stock, IOptions<EcommerceOptions> options, OrderMailer mailer, StaffCaller caller, StaffPermissionService permissions,
    OrderAccess access, IAuditTrail? trail = null, IEventPublisher? events = null) : IFulfilmentService
{
    public async Task<IReadOnlyList<ShipmentDto>?> ListShipmentsAsync(Guid orderId, CancellationToken ct = default)
    {
        if (!await access.SeesAsync(orderId, ct)) return null;
        return await ShipmentQueries.ForOrderAsync(db, orderId, ct);
    }

    public async Task<IReadOnlyList<AllocationDto>?> ListAllocationsAsync(Guid orderId, CancellationToken ct = default)
    {
        if (!await access.SeesAsync(orderId, ct)) return null;
        var rows = await OnlineSupply.AllocationsAsync(db, options.Value, orderId, ct);
        var lines = await db.Set<OrderLine>().AsNoTracking().Where(l => l.OrderId == orderId).ToDictionaryAsync(l => l.Id, ct);
        var ids = rows.Select(r => r.LocationId).Distinct().ToList();
        var places = await db.Set<StockLocation>().AsNoTracking().Where(l => ids.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        var may = new Dictionary<Guid, bool>();
        foreach (var id in ids) may[id] = await access.MayFulfilAtAsync(id, ct);
        return rows.OrderBy(r => places[r.LocationId].Name, StringComparer.OrdinalIgnoreCase).ThenBy(r => lines[r.OrderLineId].Position)
            .Select(r => new AllocationDto(r.OrderLineId, lines[r.OrderLineId].Name, lines[r.OrderLineId].Sku, r.LocationId,
                places[r.LocationId].Code, places[r.LocationId].Name, r.Quantity, r.QuantityShipped, may[r.LocationId])).ToList();
    }

    public async Task<int> AwaitingAllocationCountAsync(CancellationToken ct = default) =>
        await (await access.VisibleAsync(db.Set<Order>().AsNoTracking(), ct)).CountAsync(o => o.AwaitingAllocation && (o.Stage == OrderStage.Placed || o.Stage == OrderStage.Processing), ct);

    public async Task<AllocationChoicesDto?> GetAllocationChoicesAsync(Guid orderId, CancellationToken ct = default)
    {
        if (!await access.SeesAsync(orderId, ct)) return null;
        var order = await db.Set<Order>().AsNoTracking().Where(o => o.Id == orderId).Select(o => new { o.Stage, o.AwaitingAllocation }).FirstOrDefaultAsync(ct);
        if (order is null) return null;
        if (order.Stage is not (OrderStage.Placed or OrderStage.Processing)) return new(false, []);

        var allocations = await OnlineSupply.AllocationsAsync(db, options.Value, orderId, ct);
        var lines = await db.Set<OrderLine>().AsNoTracking().Where(l => l.OrderId == orderId && l.QuantityShipped < l.Quantity).OrderBy(l => l.Position).ToListAsync(ct);
        var suppliers = await OnlineSupply.LocationsAsync(db, options.Value, ct);
        var places = suppliers.Concat(allocations.Select(a => a.LocationId)).Distinct().ToList();
        var names = await db.Set<StockLocation>().AsNoTracking().Where(l => places.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => l.Name, ct);
        var products = lines.Select(l => l.ProductId).ToList();
        var levels = await db.Set<StockLevel>().AsNoTracking().Where(l => products.Contains(l.ProductId) && places.Contains(l.LocationId)).ToListAsync(ct);

        var canDecide = true;
        foreach (var place in places) canDecide &= await access.MayFulfilAtAsync(place, ct);
        return new(order.AwaitingAllocation, lines.Select(line =>
        {
            var held = allocations.Where(a => a.OrderLineId == line.Id).ToDictionary(a => a.LocationId, a => a.Quantity - a.QuantityShipped);
            var offered = places.Where(p => suppliers.Contains(p) || held.GetValueOrDefault(p) > 0)
                .Select(p => new AllocationChoiceDto(p, names[p], held.GetValueOrDefault(p),
                    (int)Math.Clamp(Math.Floor(levels.Where(l => l.ProductId == line.ProductId && l.LocationId == p).Sum(l => l.Quantity)), 0, int.MaxValue)))
                .ToList();
            return new AllocationChoiceLineDto(line.Id, line.Name, line.Sku, line.Quantity - line.QuantityShipped, offered);
        }).ToList(), canDecide);
    }

    public async Task<AllocationChoicesDto?> DecideAllocationAsync(Guid orderId, AllocationDecisionInput input, string? actor = null, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (!await access.SeesAsync(orderId, ct)) return null;
        var order = await db.Set<Order>().AsNoTracking().Where(o => o.Id == orderId).Select(o => new { o.Stage, o.Number, o.AwaitingAllocation }).FirstOrDefaultAsync(ct);
        if (order is null) return null;
        if (order.Stage is not (OrderStage.Placed or OrderStage.Processing))
            throw new PiranhaCommerceConflictException($"An order that is {order.Stage} has nothing left to move.");

        var shares = input.Shares ?? [];
        var products = await db.Set<OrderLine>().AsNoTracking().Where(l => l.OrderId == orderId).ToDictionaryAsync(l => l.Id, l => l.ProductId, ct);
        if (shares.Any(s => !products.ContainsKey(s.OrderLineId)))
            throw new PiranhaCommerceValidationException(nameof(AllocationDecisionInput.Shares), "One of those items is not on this order.");
        var suppliers = await OnlineSupply.LocationsAsync(db, options.Value, ct);
        var already = await OnlineSupply.AllocationsAsync(db, options.Value, orderId, ct);
        if (shares.Any(s => s.Quantity > 0 && !suppliers.Contains(s.LocationId) && !already.Any(a => a.OrderLineId == s.OrderLineId && a.LocationId == s.LocationId)))
            throw new PiranhaCommerceValidationException(nameof(AllocationDecisionInput.Shares), "Choose from the locations that supply online orders.");

        // Moving stock from one location to another takes it off one shelf and puts it on the other: both must be places they fulfil for.
        // Confirming an order that is waiting releases all of it, so that needs every location that still has something to send.
        foreach (var place in already.Where(a => (order.AwaitingAllocation || shares.Any(s => s.OrderLineId == a.OrderLineId)) && a.QuantityShipped < a.Quantity).Select(a => a.LocationId)
                     .Concat(shares.Where(s => s.Quantity > 0).Select(s => s.LocationId)).Distinct())
            await access.EnsureFulfilAtAsync(place, ct);
        foreach (var place in shares.Where(s => s.Quantity > 0).GroupBy(s => s.LocationId))
            await stock.EnsureLevelsAsync(place.Select(s => products[s.OrderLineId]), place.Key, ct); // before the transaction

        var reference = OrderNumbers.Format(order.Number);
        var strategy = db.Database.CreateExecutionStrategy();
        try
        {
            // The input says how things should end up, so running this again after a lost commit changes nothing further.
            await strategy.ExecuteAsync(async () =>
            {
                db.ChangeTracker.Clear();
                await using var transaction = await db.Database.BeginTransactionAsync(ct);

                // The order row first, as for shipping and cancelling, so the three take turns.
                var held = await db.Set<Order>().Where(o => o.Id == orderId && (o.Stage == OrderStage.Placed || o.Stage == OrderStage.Processing))
                    .ExecuteUpdateAsync(s => s.SetProperty(o => o.UpdatedUtc, (DateTimeOffset?)DateTimeOffset.UtcNow), ct);
                if (held == 0) throw new PiranhaCommerceConflictException("The order was changed by someone else. Reload it and try again.");
                var wasWaiting = await db.Set<Order>().AsNoTracking().Where(o => o.Id == orderId).Select(o => o.AwaitingAllocation).FirstAsync(ct);

                var lines = await db.Set<OrderLine>().AsNoTracking().Where(l => l.OrderId == orderId).ToDictionaryAsync(l => l.Id, ct);
                var rows = await OnlineSupply.StoreAsync(db, options.Value, orderId, ct);
                var changes = new List<StockChange>();
                foreach (var wanted in shares.GroupBy(s => s.OrderLineId))
                {
                    var line = lines[wanted.Key];
                    var toSend = line.Quantity - line.QuantityShipped;
                    if (wanted.Sum(s => (long)s.Quantity) != toSend)
                        throw new PiranhaCommerceConflictException($"\"{line.Name}\" has {toSend} left to send; the locations chosen for it must add up to that.");

                    var current = rows.Where(r => r.OrderLineId == line.Id).ToDictionary(r => r.LocationId);
                    foreach (var location in current.Keys.Union(wanted.Select(s => s.LocationId)))
                    {
                        var row = current.GetValueOrDefault(location);
                        var sentHere = row?.QuantityShipped ?? 0;
                        var before = (row?.Quantity ?? 0) - sentHere;
                        var after = wanted.FirstOrDefault(s => s.LocationId == location)?.Quantity ?? 0;
                        if (before == after) continue;

                        changes.Add(new StockChange(line.ProductId, before - after, "Order moved", reference, $"\"{line.Name}\"", location));
                        if (row is null) db.Add(new OrderAllocation { OrderId = orderId, OrderLineId = line.Id, LocationId = location, Quantity = after });
                        else if (sentHere + after == 0) await db.Set<OrderAllocation>().Where(a => a.Id == row.Id).ExecuteDeleteAsync(ct);
                        else await db.Set<OrderAllocation>().Where(a => a.Id == row.Id).ExecuteUpdateAsync(s => s.SetProperty(a => a.Quantity, sentHere + after), ct);
                    }
                }

                if (changes.Count > 0) await stock.ApplyInTransactionAsync(changes, changes[0].LocationId!.Value, allowNegative: false, actor, ct);
                if (wasWaiting) await db.Set<Order>().Where(o => o.Id == orderId).ExecuteUpdateAsync(s => s.SetProperty(o => o.AwaitingAllocation, false), ct);
                if (trail is not null && (wasWaiting || changes.Count > 0))
                    await trail.RecordUpdateAsync("Order", orderId.ToString(), order.Number.ToString(),
                        [new AuditChange("Sent from", wasWaiting ? "Waiting for a decision" : null, changes.Count > 0 ? "Stock moved" : "Confirmed")], ct);
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            });
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceConflictException("That could not be saved. Please try again.");
        }
        return await GetAllocationChoicesAsync(orderId, ct);
    }

    public async Task<ShipmentDto?> ShipAsync(Guid orderId, ShipmentInput input, string? actor = null, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (!await access.SeesAsync(orderId, ct)) return null;
        if (input.LocationId is { } leavingFrom) await access.EnsureFulfilAtAsync(leavingFrom, ct);
        var mayShipFrom = await access.FulfilLocationsAsync(ct); // null: from anywhere

        var state = await db.Set<Order>().AsNoTracking().Where(o => o.Id == orderId).Select(o => new { o.Stage, o.AwaitingAllocation }).FirstOrDefaultAsync(ct);
        if (state is null) return null;
        var stage = state.Stage;
        if (stage != OrderStage.Processing)
            throw new PiranhaCommerceConflictException(stage == OrderStage.Placed
                ? "Move the order to Processing before sending it."
                : $"An order that is {stage} cannot be shipped.");
        if (state.AwaitingAllocation) throw new PiranhaCommerceConflictException("Confirm where this order is sent from first.");

        // A chosen carrier gives the name, and the tracking link when the tracking number is known; the parcel keeps these as copies.
        if (input.CarrierId is { } carrierId)
        {
            var carrier = await db.Set<ShippingCarrier>().AsNoTracking().FirstOrDefaultAsync(c => c.Id == carrierId && c.Active, ct)
                ?? throw new PiranhaCommerceValidationException(nameof(ShipmentInput.CarrierId), "Choose one of the shop's carriers that is switched on.");
            input.Carrier = carrier.Name;
            if (string.IsNullOrWhiteSpace(input.TrackingUrl) && ShippingCarriers.TrackingUrl(carrier.TrackingUrlTemplate, input.TrackingNumber) is { Length: <= 500 } link) input.TrackingUrl = link;
        }

        var parcelIds = new Dictionary<Guid, Guid>(); // by location; kept outside the retried delegate so a retry can recognise its own success
        var strategy = db.Database.CreateExecutionStrategy();
        try
        {
            await strategy.ExecuteInTransactionAsync(
                async token =>
                {
                    db.ChangeTracker.Clear();
                    var now = DateTimeOffset.UtcNow;

                    // The order row first, and only while it is still being processed. A simultaneous cancel takes the same lock
                    // first (or after), so a parcel can never leave from an order that has just been cancelled, and the reverse.
                    var held = await db.Set<Order>().Where(o => o.Id == orderId && o.Stage == OrderStage.Processing)
                        .ExecuteUpdateAsync(s => s.SetProperty(o => o.UpdatedUtc, (DateTimeOffset?)now), token);
                    if (held == 0) throw new PiranhaCommerceConflictException("The order was changed by someone else. Reload it and try again.");

                    var lines = await db.Set<OrderLine>().AsNoTracking().Where(l => l.OrderId == orderId).OrderBy(l => l.Position)
                        .Select(l => new { l.Id, l.Quantity, l.QuantityShipped }).ToListAsync(token);
                    var allocations = await OnlineSupply.StoreAsync(db, options.Value, orderId, token);
                    var orderNumber = await db.Set<Order>().AsNoTracking().Where(o => o.Id == orderId).Select(o => o.Number).FirstAsync(token);

                    foreach (var (location, wanted) in Parcels(input, lines.Select(l => (l.Id, l.Quantity - l.QuantityShipped)).ToList(), allocations, mayShipFrom))
                    {
                        foreach (var (lineId, quantity) in wanted)
                        {
                            // The guards: only while it keeps shipped within what was bought, and within what was taken from here, so two
                            // people cannot both send the last one.
                            var done = await db.Set<OrderLine>().Where(l => l.Id == lineId && l.OrderId == orderId && l.QuantityShipped + quantity <= l.Quantity)
                                .ExecuteUpdateAsync(s => s.SetProperty(l => l.QuantityShipped, l => l.QuantityShipped + quantity), token);
                            if (done > 0)
                                done = await db.Set<OrderAllocation>().Where(a => a.OrderLineId == lineId && a.LocationId == location && a.QuantityShipped + quantity <= a.Quantity)
                                    .ExecuteUpdateAsync(s => s.SetProperty(a => a.QuantityShipped, a => a.QuantityShipped + quantity), token);
                            if (done == 0) throw new PiranhaCommerceConflictException("That is more than is left to send. Reload the order and check what has already gone.");
                        }

                        if (!parcelIds.TryGetValue(location, out var parcelId)) parcelIds[location] = parcelId = Guid.NewGuid();
                        var parcel = new Shipment
                        {
                            Id = parcelId, OrderId = orderId, LocationId = location, ShippedUtc = now, Actor = actor,
                            Carrier = Trimmed(input.Carrier), TrackingNumber = Trimmed(input.TrackingNumber), TrackingUrl = Trimmed(input.TrackingUrl),
                            Lines = wanted.Select(w => new ShipmentLine { ShipmentId = parcelId, OrderLineId = w.LineId, Quantity = w.Quantity }).ToList(),
                        };
                        db.Add(parcel);
                        events?.Publish(EcommerceEvents.ShipmentCreated, new { shipmentId = parcel.Id, orderId, number = orderNumber, reference = OrderNumbers.Format(orderNumber), lineCount = wanted.Count, carrier = parcel.Carrier, trackingNumber = parcel.TrackingNumber, trackingUrl = parcel.TrackingUrl, locationId = location });
                    }
                    await db.SaveChangesAsync(token);
                    // The last item has gone: the order is complete.
                    if (!await db.Set<OrderLine>().AsNoTracking().AnyAsync(l => l.OrderId == orderId && l.QuantityShipped < l.Quantity, token))
                    {
                        var completed = await db.Set<Order>().Where(o => o.Id == orderId && o.Stage == OrderStage.Processing)
                            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Stage, OrderStage.Completed).SetProperty(o => o.UpdatedUtc, (DateTimeOffset?)now), token);
                        if (completed > 0 && trail is not null)
                            await trail.RecordUpdateAsync("Order", orderId.ToString(), null, [new AuditChange("Stage", OrderStage.Processing.ToString(), OrderStage.Completed.ToString())], token);
                        if (completed > 0 && events is not null)
                        {
                            events.Publish(EcommerceEvents.OrderStageChanged, new { orderId, number = orderNumber, reference = OrderNumbers.Format(orderNumber), previousStage = OrderStage.Processing, stage = OrderStage.Completed });
                            await db.SaveChangesAsync(token);
                        }
                    }
                    return true;
                },
                async token =>
                {
                    var ids = parcelIds.Values.ToList();
                    return await db.Set<Shipment>().AsNoTracking().AnyAsync(s => ids.Contains(s.Id), token);
                },
                ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceConflictException("The shipment could not be recorded. Please try again.");
        }

        var recorded = (await ShipmentQueries.ForOrderAsync(db, orderId, ct)).Where(s => parcelIds.ContainsValue(s.Id)).ToList();
        foreach (var parcel in recorded) await mailer.ShippedAsync(orderId, parcel, ct); // after the commit; cannot fail the shipment
        return recorded[0];
    }

    private static string? Trimmed(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Turns what the caller asked to send into parcels: for each location, the lines and quantities leaving it.</summary>
    private static List<(Guid Location, List<(Guid LineId, int Quantity)> Lines)> Parcels(
        ShipmentInput input, List<(Guid Id, int Remaining)> remaining, List<OrderAllocation> allocations, IReadOnlySet<Guid>? mayShipFrom)
    {
        // Someone who fulfils for some locations sends only what those locations supply.
        var unsent = allocations.Where(a => a.QuantityShipped < a.Quantity && (mayShipFrom is null || mayShipFrom.Contains(a.LocationId))).ToList();
        if (mayShipFrom is not null && unsent.Count == 0)
            throw new PiranhaCommerceForbiddenException("Nothing still to be sent on this order comes from a location you fulfil orders for.");
        var named = input.Lines is { Count: > 0 } ? input.Lines : null;
        if (named is not null)
        {
            if (named.Select(l => l.OrderLineId).Distinct().Count() != named.Count)
                throw new PiranhaCommerceValidationException(nameof(ShipmentInput.Lines), "List each item once.");
            foreach (var l in named)
            {
                var line = remaining.FirstOrDefault(r => r.Id == l.OrderLineId);
                if (line.Id == Guid.Empty) throw new PiranhaCommerceValidationException(nameof(ShipmentInput.Lines), "One of those items is not on this order.");
                if (l.Quantity > line.Remaining) throw new PiranhaCommerceConflictException($"Only {line.Remaining} of that item is left to send.");
            }
        }
        else if (remaining.All(r => r.Remaining <= 0)) throw new PiranhaCommerceConflictException("Everything on this order has already been sent.");

        int At(Guid line, Guid location) => unsent.Where(a => a.OrderLineId == line && a.LocationId == location).Sum(a => a.Quantity - a.QuantityShipped);

        // With no location named and nothing picked out, everything goes: one parcel from each location.
        if (named is null && input.LocationId is null)
            return unsent.GroupBy(a => a.LocationId)
                .Select(g => (g.Key, g.Select(a => (a.OrderLineId, a.Quantity - a.QuantityShipped)).ToList())).ToList();

        Guid from;
        if (input.LocationId is { } chosen) from = chosen;
        else
        {
            var possible = unsent.Select(a => a.LocationId).Distinct().Where(l => named!.All(n => At(n.OrderLineId, l) >= n.Quantity)).ToList();
            from = possible.Count == 1 ? possible[0]
                : throw new PiranhaCommerceValidationException(nameof(ShipmentInput.LocationId), "These items were taken from more than one location. Say which one this parcel leaves from.");
        }

        var wanted = named is null
            ? unsent.Where(a => a.LocationId == from).Select(a => (a.OrderLineId, a.Quantity - a.QuantityShipped)).ToList()
            : named.Select(n => (n.OrderLineId, n.Quantity)).ToList();
        if (wanted.Count == 0) throw new PiranhaCommerceConflictException("There is nothing left to send from that location.");
        foreach (var (line, quantity) in wanted)
            if (quantity > At(line, from)) throw new PiranhaCommerceConflictException($"Only {At(line, from)} of that item is left to send from that location.");
        return [(from, wanted)];
    }
    public async Task<IReadOnlyList<ReturnDto>?> ListReturnsAsync(Guid orderId, CancellationToken ct = default)
    {
        if (!await access.SeesAsync(orderId, ct)) return null;
        var returns = await db.Set<OrderReturn>().AsNoTracking().Where(r => r.OrderId == orderId).OrderBy(r => r.CreatedUtc).ThenBy(r => r.Id).ToListAsync(ct);
        if (returns.Count == 0) return [];
        var ids = returns.Select(r => r.Id).ToList();
        var lines = await db.Set<OrderReturnLine>().AsNoTracking().Where(l => ids.Contains(l.OrderReturnId))
            .Join(db.Set<OrderLine>(), rl => rl.OrderLineId, ol => ol.Id, (rl, ol) => new { rl.OrderReturnId, rl.OrderLineId, ol.Name, ol.Sku, rl.Quantity, rl.Restocked, ol.Position })
            .OrderBy(x => x.Position).ToListAsync(ct);
        return returns.Select(r => new ReturnDto(r.Id, r.OrderId, r.CreatedUtc, r.Reason, r.Note, r.Actor, r.SuggestedRefund, r.ShippingIncluded,
            lines.Where(l => l.OrderReturnId == r.Id).Select(l => new ReturnLineDto(l.OrderLineId, l.Name, l.Sku, l.Quantity, l.Restocked)).ToList())).ToList();
    }

    public async Task<ReturnDto?> RecordReturnAsync(Guid orderId, ReturnInput input, string? actor = null, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (!await access.SeesAsync(orderId, ct)) return null;
        if (input.Lines.Select(l => l.OrderLineId).Distinct().Count() != input.Lines.Count)
            throw new PiranhaCommerceValidationException(nameof(ReturnInput.Lines), "List each item once.");

        var order = await db.Set<Order>().AsNoTracking().Where(o => o.Id == orderId).Select(o => new { o.Number, o.ShippingTotal, o.ShippingTax }).FirstOrDefaultAsync(ct);
        if (order is null) return null;

        // Where goods can go back: places that still hold stock. By default each goes back where it was sent from.
        var holding = (await db.Set<StockLocation>().AsNoTracking().Where(l => l.Active && l.HoldsStock).Select(l => l.Id).ToListAsync(ct)).ToHashSet();
        if (input.LocationId is { } named && !holding.Contains(named))
            throw new PiranhaCommerceValidationException(nameof(ReturnInput.LocationId), "Choose a location that is active and holds stock.");
        var otherwise = (await OnlineSupply.LocationsAsync(db, options.Value, ct))[0];
        var sent = (await OnlineSupply.AllocationsAsync(db, options.Value, orderId, ct)).Where(a => a.QuantityShipped > 0).OrderBy(a => a.LocationId).ToList();
        Guid Home(Guid location) => input.LocationId ?? (holding.Contains(location) ? location : otherwise);

        // Goods come back to the location that sent them, so only someone who fulfils orders for every location that sent an item can take it back.
        if (await access.FulfilLocationsAsync(ct) is { } mayTakeBack
            && input.Lines.Any(l => sent.Any(a => a.OrderLineId == l.OrderLineId && !mayTakeBack.Contains(a.LocationId))))
            throw new PiranhaCommerceForbiddenException("Some of those items were sent from a location you do not fulfil orders for.");

        var ownLines = await db.Set<OrderLine>().AsNoTracking().Where(l => l.OrderId == orderId).Select(l => new { l.Id, l.ProductId }).ToListAsync(ct);
        var restocking = input.Lines.Where(l => l.Restock).Join(ownLines, l => l.OrderLineId, o => o.Id, (l, o) => o).ToList();

        // Sending goods somewhere they did not come from adds stock there, which is a stock right at that location.
        if (input.LocationId is { } elsewhere && caller.UserId is { } who
            && restocking.Any(l => !sent.Any(a => a.OrderLineId == l.Id) || sent.Any(a => a.OrderLineId == l.Id && a.LocationId != elsewhere))
            && !(await permissions.ForUserAsync(who, ct)).HasAt(Permissions.StockAdjust, elsewhere))
            throw new PiranhaCommerceForbiddenException("You cannot adjust stock at that location. Leave the goods to go back where they were sent from.");

        foreach (var place in restocking.SelectMany(l => sent.Where(a => a.OrderLineId == l.Id).Select(a => Home(a.LocationId)).Append(input.LocationId ?? otherwise)
                     .Select(location => (location, l.ProductId))).Distinct().GroupBy(x => x.location))
            await stock.EnsureLevelsAsync(place.Select(x => x.ProductId), place.Key, ct); // before the transaction

        var returnId = Guid.NewGuid();
        var reference = OrderNumbers.Format(order.Number);
        var strategy = db.Database.CreateExecutionStrategy();
        try
        {
            await strategy.ExecuteInTransactionAsync(
                async token =>
                {
                    db.ChangeTracker.Clear();
                    var now = DateTimeOffset.UtcNow;

                    // The order row first (the same order as shipping and cancelling), so returns on one order are checked one after another.
                    await db.Set<Order>().Where(o => o.Id == orderId).ExecuteUpdateAsync(s => s.SetProperty(o => o.UpdatedUtc, (DateTimeOffset?)now), token);

                    var lines = await db.Set<OrderLine>().AsNoTracking().Where(l => l.OrderId == orderId).ToListAsync(token);
                    var suggested = 0m;
                    var stockChanges = new List<StockChange>();
                    var returnLines = new List<OrderReturnLine>();
                    foreach (var item in input.Lines)
                    {
                        var line = lines.FirstOrDefault(l => l.Id == item.OrderLineId)
                                   ?? throw new PiranhaCommerceValidationException(nameof(ReturnInput.Lines), "One of those items is not on this order.");
                        if (item.Quantity > line.QuantityShipped - line.QuantityReturned)
                            throw new PiranhaCommerceConflictException(line.QuantityShipped == 0
                                ? $"\"{line.Name}\" has not been sent yet, so it cannot come back."
                                : $"Only {line.QuantityShipped - line.QuantityReturned} of \"{line.Name}\" can still be returned.");

                        // The guard, as for shipping: shipped and returned never cross, however many people record at once.
                        var done = await db.Set<OrderLine>().Where(l => l.Id == line.Id && l.QuantityReturned + item.Quantity <= l.QuantityShipped)
                            .ExecuteUpdateAsync(s => s.SetProperty(l => l.QuantityReturned, l => l.QuantityReturned + item.Quantity), token);
                        if (done == 0) throw new PiranhaCommerceConflictException("That is more than can still be returned. Reload the order and check.");

                        suggested += RefundSuggestion.ForLine(line.LineTotal, line.DiscountAmount, line.TaxAmount, line.Quantity, line.QuantityReturned, item.Quantity);
                        returnLines.Add(new OrderReturnLine { OrderReturnId = returnId, OrderLineId = line.Id, Quantity = item.Quantity, Restocked = item.Restock });
                        if (item.Restock)
                        {
                            // Earlier returns are counted off the locations first, so none gets back more than it sent.
                            var skip = line.QuantityReturned;
                            var left = item.Quantity;
                            foreach (var from in sent.Where(a => a.OrderLineId == line.Id))
                            {
                                var skipped = Math.Min(skip, from.QuantityShipped);
                                skip -= skipped;
                                var back = Math.Min(left, from.QuantityShipped - skipped);
                                if (back <= 0) continue;
                                stockChanges.Add(new StockChange(line.ProductId, back, "Returned", reference, "\"" + line.Name + "\"", Home(from.LocationId)));
                                left -= back;
                            }
                            if (left > 0) stockChanges.Add(new StockChange(line.ProductId, left, "Returned", reference, "\"" + line.Name + "\"", input.LocationId ?? otherwise));
                        }
                    }

                    if (input.ReturnRequestId is { } requestId)
                    {
                        // Only an approved request of this order, and only once: the conditional update decides between simultaneous recordings.
                        var marked = await db.Set<ReturnRequest>().Where(r => r.Id == requestId && r.OrderId == orderId && r.Status == ReturnRequestStatus.Approved)
                            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ReturnRequestStatus.Received).SetProperty(r => r.ReceivedReturnId, (Guid?)returnId), token);
                        if (marked == 0) throw new PiranhaCommerceConflictException("That return request is not an approved one for this order, or has already been received.");
                    }

                    if (input.IncludeShipping)
                    {
                        if (await db.Set<OrderReturn>().AsNoTracking().AnyAsync(r => r.OrderId == orderId && r.ShippingIncluded, token))
                            throw new PiranhaCommerceConflictException("The delivery charge is already part of an earlier return on this order.");
                        suggested += order.ShippingTotal + order.ShippingTax;
                    }

                    events?.Publish(EcommerceEvents.ReturnCreated, new { returnId, orderId, number = order.Number, reference, suggestedRefund = suggested, lineCount = returnLines.Count });
                    db.Add(new OrderReturn
                    {
                        Id = returnId, OrderId = orderId, CreatedUtc = now, Reason = input.Reason.Trim(),
                        Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), Actor = actor,
                        LocationId = input.LocationId ?? stockChanges.FirstOrDefault()?.LocationId ?? otherwise,
                        SuggestedRefund = suggested, ShippingIncluded = input.IncludeShipping, Lines = returnLines,
                    });
                    if (stockChanges.Count > 0)
                        await stock.ApplyInTransactionAsync(stockChanges, otherwise, allowNegative: true, actor, token);
                    await db.SaveChangesAsync(token);
                    return true;
                },
                async token => await db.Set<OrderReturn>().AsNoTracking().AnyAsync(r => r.Id == returnId, token),
                ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceConflictException("The return could not be recorded. Please try again.");
        }

        return (await ListReturnsAsync(orderId, ct))!.First(r => r.Id == returnId);
    }
}
