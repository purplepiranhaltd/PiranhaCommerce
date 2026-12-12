using PiranhaCommerce.Core.Events;
using PiranhaCommerce.Core.Audit;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// One parcel sent to the buyer: which lines (and how many of each) left, when, and how to track it. Shipments are a record, never
/// edited. They do not touch stock: the stock was taken from the shelf when the order was placed.
/// </summary>
public class Shipment : Entity
{
    public Guid OrderId { get; set; }
    /// <summary>Where it was sent from. Empty for parcels recorded before this was kept. Never shown to the buyer.</summary>
    public Guid? LocationId { get; set; }
    public DateTimeOffset ShippedUtc { get; set; }
    public string? Carrier { get; set; }
    public string? TrackingNumber { get; set; }
    /// <summary>An http(s) address the buyer can follow. Checked on the way in, because it is shown to the buyer as a link.</summary>
    public string? TrackingUrl { get; set; }
    public string? Actor { get; set; }
    public List<ShipmentLine> Lines { get; set; } = [];
}

public class ShipmentLine : Entity
{
    public Guid ShipmentId { get; set; }
    public Guid OrderLineId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>
/// Goods that came back from the buyer, recorded when they arrive. Putting them back on the shelf is a choice per line (a damaged
/// item is written off, not restocked). Money is separate: <see cref="SuggestedRefund"/> is only a suggestion; the refund is its own
/// payment record, made by staff or sent through the payment provider.
/// </summary>
public class OrderReturn : Entity
{
    public Guid OrderId { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public required string Reason { get; set; }
    public string? Note { get; set; }
    public string? Actor { get; set; }
    /// <summary>Where restocked goods went back. Recorded so that locations can matter later.</summary>
    public Guid LocationId { get; set; }
    public decimal SuggestedRefund { get; set; }
    /// <summary>True when this return also covers the delivery charge (and its tax). Only one return per order may.</summary>
    public bool ShippingIncluded { get; set; }
    public List<OrderReturnLine> Lines { get; set; } = [];
}

public class OrderReturnLine : Entity
{
    public Guid OrderReturnId { get; set; }
    public Guid OrderLineId { get; set; }
    public int Quantity { get; set; }
    public bool Restocked { get; set; }
}

// ---- Inputs and DTOs -------------------------------------------------------------------------------------------------------

public sealed class FulfilmentLineInput
{
    public Guid OrderLineId { get; set; }

    [Range(1, OrderLineQuantity.Max)]
    public int Quantity { get; set; }
}

public static class OrderLineQuantity
{
    public const int Max = 100_000;
}

public sealed class ShipmentInput : IValidatableObject
{
    /// <summary>The lines in this parcel. Leave out (or empty) to send everything not yet sent.</summary>
    public List<FulfilmentLineInput>? Lines { get; set; }

    /// <summary>
    /// Where the parcel is sent from. Needed when the lines named were taken from more than one location. Left out with no lines, an order
    /// split between locations is recorded as one parcel from each.
    /// </summary>
    public Guid? LocationId { get; set; }

    /// <summary>One of the shop's carriers (<c>/configuration/shipping-carriers</c>): its name is used as the carrier, and the tracking link is built from its template and the tracking number unless <see cref="TrackingUrl"/> is given.</summary>
    public Guid? CarrierId { get; set; }

    [StringLength(100)] public string? Carrier { get; set; }
    [StringLength(100)] public string? TrackingNumber { get; set; }
    [StringLength(500)] public string? TrackingUrl { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(TrackingUrl)
            && !(Uri.TryCreate(TrackingUrl.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            yield return new ValidationResult("The tracking link must be a web address starting with http:// or https://.", [nameof(TrackingUrl)]);
        if (Lines is { Count: > 200 })
            yield return new ValidationResult("Too many lines.", [nameof(Lines)]);
        else if (Lines is not null && Lines.Any(l => l is null || l.Quantity < 1 || l.Quantity > OrderLineQuantity.Max))
            yield return new ValidationResult($"Each quantity must be between 1 and {OrderLineQuantity.Max}.", [nameof(Lines)]); // nested lines are not checked by their own attributes, and a negative one would un-send goods
    }
}

public sealed class ReturnLineInput
{
    public Guid OrderLineId { get; set; }

    [Range(1, OrderLineQuantity.Max)]
    public int Quantity { get; set; }

    /// <summary>Put the goods back on the shelf (default). Untick for damaged or unsellable goods.</summary>
    public bool Restock { get; set; } = true;
}

public sealed class ReturnInput : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Reason { get; set; } = "";

    [StringLength(1000)] public string? Note { get; set; }

    public List<ReturnLineInput> Lines { get; set; } = [];

    /// <summary>The approved buyer request these goods answer, if any. It is marked Received. Must belong to this order and be Approved.</summary>
    public Guid? ReturnRequestId { get; set; }

    /// <summary>
    /// Where the goods came back to, for those put back on the shelf. Left out, they go back where they were sent from. Naming anywhere
    /// else needs the right to adjust stock there.
    /// </summary>
    public Guid? LocationId { get; set; }

    /// <summary>Include the delivery charge in the suggested refund. Allowed once per order.</summary>
    public bool IncludeShipping { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Lines is null || Lines.Count == 0) yield return new ValidationResult("Choose at least one item that came back.", [nameof(Lines)]);
        else if (Lines.Count > 200) yield return new ValidationResult("Too many lines.", [nameof(Lines)]);
        else if (Lines.Any(l => l is null || l.Quantity < 1 || l.Quantity > OrderLineQuantity.Max))
            yield return new ValidationResult($"Each quantity must be between 1 and {OrderLineQuantity.Max}.", [nameof(Lines)]); // a negative one would un-return goods and take stock off the shelf
    }
}

public sealed record ShipmentLineDto(Guid OrderLineId, string Name, string? Sku, int Quantity);

/// <summary>What a buyer may see of a shipment: no member of staff.</summary>
public sealed record ShipmentSummaryDto(Guid Id, DateTimeOffset ShippedUtc, string? Carrier, string? TrackingNumber, string? TrackingUrl, IReadOnlyList<ShipmentLineDto> Lines);

public sealed record ShipmentDto(
    Guid Id, Guid OrderId, DateTimeOffset ShippedUtc, string? Carrier, string? TrackingNumber, string? TrackingUrl, string? Actor, IReadOnlyList<ShipmentLineDto> Lines,
    Guid? LocationId = null);

/// <summary>How much of an order line was taken from a location, and how much of that has gone. For staff only.</summary>
/// <param name="CanFulfil">The person asking may send, and take back, what this location supplies.</param>
public sealed record AllocationDto(Guid OrderLineId, string Name, string? Sku, Guid LocationId, string LocationCode, string LocationName, int Quantity, int QuantityShipped, bool CanFulfil = true);

public sealed record ReturnLineDto(Guid OrderLineId, string Name, string? Sku, int Quantity, bool Restocked);

public sealed record ReturnDto(
    Guid Id, Guid OrderId, DateTimeOffset CreatedUtc, string Reason, string? Note, string? Actor, decimal SuggestedRefund, bool ShippingIncluded,
    IReadOnlyList<ReturnLineDto> Lines);

/// <summary>Where one line's unsent items could be taken from. <paramref name="Held"/> is what the order has set aside there now, <paramref name="Free"/> what else is on the shelf.</summary>
public sealed record AllocationChoiceDto(Guid LocationId, string LocationName, int Held, int Free);

public sealed record AllocationChoiceLineDto(Guid OrderLineId, string Name, string? Sku, int ToSend, IReadOnlyList<AllocationChoiceDto> Locations);

/// <param name="AwaitingDecision">Nothing can be sent until staff have confirmed or changed where it comes from.</param>
/// <param name="CanDecide">The person asking fulfils orders for every location involved, which moving stock between them needs.</param>
public sealed record AllocationChoicesDto(bool AwaitingDecision, IReadOnlyList<AllocationChoiceLineDto> Lines, bool CanDecide = true);

public sealed class AllocationShareInput
{
    public Guid OrderLineId { get; set; }
    public Guid LocationId { get; set; }
    public int Quantity { get; set; }
}

public sealed class AllocationDecisionInput : IValidatableObject
{
    /// <summary>
    /// Where each line's unsent items are to come from. The shares given for a line must add up to what is left to send; a line not listed
    /// stays as it is. Leave out altogether to confirm what is already set aside.
    /// </summary>
    public List<AllocationShareInput>? Shares { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Shares is { Count: > 1000 }) yield return new ValidationResult("Too many shares.", [nameof(Shares)]);
        else if (Shares is not null && Shares.Any(s => s is null || s.Quantity < 0 || s.Quantity > OrderLineQuantity.Max))
            yield return new ValidationResult($"Each quantity must be between 0 and {OrderLineQuantity.Max}.", [nameof(Shares)]);
        else if (Shares is not null && Shares.Select(s => (s.OrderLineId, s.LocationId)).Distinct().Count() != Shares.Count)
            yield return new ValidationResult("List each item once for each location.", [nameof(Shares)]);
    }
}

// ---- Refund suggestion -----------------------------------------------------------------------------------------------------

public static class RefundSuggestion
{
    /// <summary>
    /// What the buyer paid for the whole line: its price, less its share of any discount, plus its tax. Returned quantities are
    /// worked out from the CUMULATIVE share, so returning one of three in three separate returns refunds the line exactly, with no
    /// penny lost or gained to rounding.
    /// </summary>
    public static decimal ForLine(decimal lineTotal, decimal discount, decimal tax, int ordered, int alreadyReturned, int returningNow)
    {
        if (ordered <= 0 || returningNow <= 0) return 0m;
        var net = lineTotal - discount + tax;
        decimal Share(int n) => decimal.Round(net * n / ordered, 2, MidpointRounding.AwayFromZero);
        return Share(alreadyReturned + returningNow) - Share(alreadyReturned);
    }
}

// ---- Service ---------------------------------------------------------------------------------------------------------------

public interface IFulfilmentService
{
    /// <summary>Oldest first. Null when the order does not exist.</summary>
    Task<IReadOnlyList<ShipmentDto>?> ListShipmentsAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>
    /// Records a parcel leaving. Only an order being processed can ship. When the last line has gone the order becomes completed, in
    /// the same transaction. Null when the order does not exist; conflict when it cannot be shipped or would send more than was bought.
    /// </summary>
    [RequiresPermission(Permissions.OrdersFulfil)]
    Task<ShipmentDto?> ShipAsync(Guid orderId, ShipmentInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>Which locations the order's stock was taken from. Null when the order does not exist.</summary>
    Task<IReadOnlyList<AllocationDto>?> ListAllocationsAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>What could be moved where, for an order still being sent. Null when the order does not exist.</summary>
    Task<AllocationChoicesDto?> GetAllocationChoicesAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>
    /// Confirms where the order is sent from, or moves unsent items to other supplying locations: the stock goes back on one shelf and
    /// comes off the other, in one transaction. Conflict when a location has not got enough.
    /// </summary>
    [RequiresPermission(Permissions.OrdersFulfil)]
    Task<AllocationChoicesDto?> DecideAllocationAsync(Guid orderId, AllocationDecisionInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>Orders waiting for staff to say where they are sent from.</summary>
    Task<int> AwaitingAllocationCountAsync(CancellationToken ct = default);

    /// <summary>Oldest first. Null when the order does not exist.</summary>
    Task<IReadOnlyList<ReturnDto>?> ListReturnsAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>
    /// Records goods that came back, putting the chosen lines back on the shelf, in one transaction. Only what was shipped (and not
    /// already returned) can come back. Does not move any money: it suggests a refund, which staff then make.
    /// </summary>
    [RequiresPermission(Permissions.OrdersFulfil)]
    Task<ReturnDto?> RecordReturnAsync(Guid orderId, ReturnInput input, string? actor = null, CancellationToken ct = default);
}

internal static class ShipmentQueries
{
    public static async Task<List<ShipmentDto>> ForOrderAsync(PiranhaCommerceDbContext db, Guid orderId, CancellationToken ct)
    {
        var shipments = await db.Set<Shipment>().AsNoTracking().Where(s => s.OrderId == orderId).OrderBy(s => s.ShippedUtc).ThenBy(s => s.Id).ToListAsync(ct);
        if (shipments.Count == 0) return [];
        var ids = shipments.Select(s => s.Id).ToList();
        var lines = await db.Set<ShipmentLine>().AsNoTracking().Where(l => ids.Contains(l.ShipmentId))
            .Join(db.Set<OrderLine>(), sl => sl.OrderLineId, ol => ol.Id, (sl, ol) => new { sl.ShipmentId, sl.OrderLineId, ol.Name, ol.Sku, sl.Quantity, ol.Position })
            .OrderBy(x => x.Position).ToListAsync(ct);
        return shipments.Select(s => new ShipmentDto(s.Id, s.OrderId, s.ShippedUtc, s.Carrier, s.TrackingNumber, s.TrackingUrl, s.Actor,
            lines.Where(l => l.ShipmentId == s.Id).Select(l => new ShipmentLineDto(l.OrderLineId, l.Name, l.Sku, l.Quantity)).ToList(), s.LocationId)).ToList();
    }

    public static ShipmentSummaryDto Summary(this ShipmentDto s) => new(s.Id, s.ShippedUtc, s.Carrier, s.TrackingNumber, s.TrackingUrl, s.Lines);
}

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
