using System.ComponentModel.DataAnnotations;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Catalog;

/// <summary>
/// A place in the business: a shop, a warehouse, a back room, or a grouping such as a region. Locations form one tree whose root is the
/// default location, which always exists.
/// </summary>
[Audited]
public class StockLocation : Entity
{
    /// <summary>Short stable identifier for integrations. Stored upper-case; unique; cannot be changed after creation.</summary>
    public required string Code { get; set; }
    public required string Name { get; set; }
    public bool Active { get; set; } = true;

    /// <summary>The location this one is inside. Null for the root, and also for a location directly under it that was made before the tree.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>False for a place that only groups others (a region, or a head office with no shelves).</summary>
    public bool HoldsStock { get; set; } = true;

    /// <summary>Where it is, as a UK postcode in the usual form (upper case, one space). Used to find the location nearest a buyer. Null when not given.</summary>
    public string? Postcode { get; set; }
}

/// <summary>Reading UK postcodes: just enough to tidy one up and tell a plausible one from a typo.</summary>
public static class UkPostcode
{
    private static readonly System.Text.RegularExpressions.Regex Shape =
        new("^[A-Z]{1,2}[0-9][A-Z0-9]?[0-9][A-Z]{2}$", System.Text.RegularExpressions.RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));

    /// <summary>Upper case with one space before the last three characters, or null when it does not look like a UK postcode.</summary>
    public static string? Normalise(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var squashed = new string(text.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
        return squashed.Length is >= 5 and <= 7 && Shape.IsMatch(squashed) ? squashed[..^3] + " " + squashed[^3..] : null;
    }
}

public static class StockLocations
{
    /// <summary>Id of the location created by the framework, used whenever a caller does not name one.</summary>
    public static readonly Guid DefaultId = new("00000000-0000-0000-0000-000000000001");
    public const string DefaultCode = "MAIN";
}

/// <summary>Quantity on hand for a product at one location. Only ever changed together with a <see cref="StockMovement"/>.</summary>
public class StockLevel
{
    public Guid ProductId { get; set; }
    public Guid LocationId { get; set; }

    /// <summary>decimal(18,4): fractional quantities allow weighed goods (EPOS). Can go negative only when a caller allows it.</summary>
    public decimal Quantity { get; set; }
}

/// <summary>Append-only audit ledger of every change to a product's stock. Never updated or deleted by the framework.</summary>
public class StockMovement : Entity
{
    public Guid ProductId { get; set; }
    public Guid LocationId { get; set; }
    public decimal Delta { get; set; }

    /// <summary>Quantity at this location immediately after the movement; null for movements recorded before balances were kept.</summary>
    public decimal? Balance { get; set; }
    public required string Reason { get; set; }
    public string? Reference { get; set; }
    public string? Actor { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}

public sealed class StockLocationInput
{
    [Required, StringLength(30, MinimumLength = 1)]
    [RegularExpression("^[A-Za-z0-9][A-Za-z0-9_-]*$", ErrorMessage = "Use letters, digits, '-' and '_' only.")]
    public string Code { get; set; } = "";

    [Required, StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = "";

    public bool Active { get; set; } = true;

    /// <summary>The location to put this one inside. Left out: under the root when creating, unchanged when updating.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>Left out: true when creating, unchanged when updating.</summary>
    public bool? HoldsStock { get; set; }

    /// <summary>A UK postcode, which lets the shop send an order from the location nearest the buyer. Left out: unchanged when updating. Empty: cleared.</summary>
    [StringLength(10)]
    public string? Postcode { get; set; }
}

/// <param name="IsDefault">The root of the tree, used whenever a caller names no location.</param>
/// <param name="ParentId">The location this one is inside; null only for the root.</param>
public sealed record StockLocationDto(Guid Id, string Code, string Name, bool Active, bool IsDefault, Guid? ParentId = null, bool HoldsStock = true, string? Postcode = null);

/// <summary>Reading the location tree. There are only ever a few locations, so it is walked in memory.</summary>
public static class StockLocationTree
{
    /// <summary>Every location once, each followed by those inside it, siblings by name, with how deep it sits (the root is 0).</summary>
    public static IReadOnlyList<(StockLocationDto Location, int Depth)> Flatten(IReadOnlyList<StockLocationDto> all)
    {
        var children = all.Where(l => l.ParentId is not null).ToLookup(l => l.ParentId!.Value);
        var result = new List<(StockLocationDto, int)>();
        var seen = new HashSet<Guid>();
        void Add(StockLocationDto location, int depth)
        {
            if (!seen.Add(location.Id)) return;
            result.Add((location, depth));
            foreach (var child in children[location.Id].OrderBy(l => l.Name, StringComparer.CurrentCultureIgnoreCase)) Add(child, depth + 1);
        }
        foreach (var root in all.Where(l => l.ParentId is null)) Add(root, 0);
        foreach (var stray in all) Add(stray, 1); // never hide a location, whatever the data says
        return result;
    }

    /// <summary>The location and everything inside it, at any depth.</summary>
    public static IReadOnlySet<Guid> SelfAndBelow(IReadOnlyList<StockLocationDto> all, Guid id)
    {
        var children = all.Where(l => l.ParentId is not null).ToLookup(l => l.ParentId!.Value, l => l.Id);
        var found = new HashSet<Guid>();
        var next = new Stack<Guid>([id]);
        while (next.TryPop(out var current))
            if (found.Add(current))
                foreach (var child in children[current]) next.Push(child);
        return found;
    }
}

/// <summary>Lets another package say a location is in use, so that it keeps holding stock and stays active.</summary>
public interface IStockLocationGuard
{
    /// <summary>Why the location must stay as it is, in words for the person changing it, or null when it may change.</summary>
    Task<string?> WhyNeededAsync(Guid locationId, CancellationToken ct = default);
}

public sealed class StockAdjustmentInput : IValidatableObject
{
    public const decimal MaxMagnitude = 1_000_000_000m;

    /// <summary>Positive adds stock, negative removes it. Up to 4 decimal places; cannot be zero.</summary>
    public decimal Delta { get; set; }

    /// <summary>Location to adjust; the default location when omitted.</summary>
    public Guid? LocationId { get; set; }

    [Required, StringLength(200, MinimumLength = 1)]
    public string Reason { get; set; } = "";

    [StringLength(200)]
    public string? Reference { get; set; }

    /// <summary>
    /// Policy, not a data rule: by default an adjustment that would take stock below zero is refused. Sales channels that must
    /// record what physically happened (e.g. EPOS selling the last item the system thought was gone) pass true; the product then
    /// appears in the negative stock report until it is corrected.
    /// </summary>
    public bool AllowNegative { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Delta == 0) yield return new("Delta cannot be zero.", [nameof(Delta)]);
        if (decimal.Round(Delta, 4) != Delta) yield return new("Delta can have at most 4 decimal places.", [nameof(Delta)]);
        if (Math.Abs(Delta) > MaxMagnitude) yield return new($"Delta must be between -{MaxMagnitude:N0} and {MaxMagnitude:N0}.", [nameof(Delta)]);
    }
}

/// <summary>Quantity at one location. <see cref="Quantity"/> on <see cref="StockLevelDto"/> is the total across locations.</summary>
public sealed record StockLocationLevelDto(Guid LocationId, string LocationCode, string LocationName, decimal Quantity);

/// <param name="InTransit">Stock sent on a transfer and not yet received. It is in none of the location quantities and not in <paramref name="Quantity"/>.</param>
public sealed record StockLevelDto(Guid ProductId, decimal Quantity, IReadOnlyList<StockLocationLevelDto> Locations, decimal InTransit = 0m);

public sealed record StockMovementDto(
    Guid Id, Guid ProductId, Guid LocationId, decimal Delta, decimal? Balance, string Reason, string? Reference, string? Actor, DateTimeOffset CreatedUtc);

public sealed record StockAdjustmentResult(StockMovementDto Movement, decimal Quantity);

/// <summary>A product whose stock, across every location, is at or below a level the shop chose: it needs reordering. (<see cref="Quantity"/> is what is on hand, not counting stock in transit.)</summary>
public sealed record LowStockDto(Guid ProductId, string Name, string? Sku, decimal Quantity);

/// <summary>A product that currently has less than nothing at a location: a recount is needed.</summary>
public sealed record NegativeStockDto(
    Guid ProductId, string ProductName, string? Sku, Guid LocationId, string LocationCode, string LocationName, decimal Quantity);

/// <summary>One line of a batch stock change made inside a caller's transaction (see <see cref="IStockService.ApplyInTransactionAsync"/>).</summary>
public sealed record StockChange(Guid ProductId, decimal Delta, string Reason, string? Reference, string? Label = null, Guid? LocationId = null);
