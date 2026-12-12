using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Shipping.Manual;

// This package is also the worked example for writing a shipping provider of your own. The parts, in the order you would write them:
//   1. Your own data (here, rate rows), mapped by an IModelContributor. The host's migrations pick it up.
//   2. The provider: IShippingRateProvider, which answers "what does this method cost for this parcel".
//   3. A service and API endpoints for staff to set it up, guarded by permissions.
//   4. A plugin class that registers them all (and, in PiranhaCommerce.Shipping.Manual.Admin, an admin page).
// A carrier that prices over the network also implements PrepareAsync: see IShippingRateProvider.

/// <summary>
/// One row of a manual method's price table. A row covers a destination (a country, <c>*</c> for every other country, or a shipping zone),
/// a weight band and a basket-value band. Its price is <see cref="Price"/> + <see cref="PercentOfGoods"/>% of the goods + <see cref="PerKg"/>
/// for every kilogram over the band's starting weight.
/// </summary>
[Audited]
public class ManualShippingRate : Entity
{
    public Guid ShippingMethodId { get; set; }

    /// <summary>The destination country (or <c>*</c>), for a rate set by country. Empty for a rate set by zone.</summary>
    public string? CountryCode { get; set; }

    /// <summary>The zone, for a rate set by zone. A method uses one kind or the other, never both.</summary>
    public Guid? ZoneId { get; set; }

    /// <summary>From this weight (inclusive) ...</summary>
    public int MinWeightGrams { get; set; }
    /// <summary>... up to this one (exclusive); null for no limit.</summary>
    public int? MaxWeightGrams { get; set; }

    /// <summary>From this basket value (goods after discounts, inclusive) ...</summary>
    public decimal MinGoodsValue { get; set; }
    /// <summary>... up to this one (exclusive); null for no limit.</summary>
    public decimal? MaxGoodsValue { get; set; }

    /// <summary>The fixed part of the price.</summary>
    public decimal Price { get; set; }
    /// <summary>Added: this percentage of the goods (for example 5 for 5%).</summary>
    public decimal PercentOfGoods { get; set; }
    /// <summary>Added: this much for each kilogram over <see cref="MinWeightGrams"/> (part kilograms count in proportion).</summary>
    public decimal PerKg { get; set; }
}

public sealed class ManualShippingRateInput : IValidatableObject
{
    /// <summary>The destination country, or * for every other country. Give this or <see cref="ZoneId"/>, not both.</summary>
    [RegularExpression(@"^(\*|[A-Za-z]{2})$", ErrorMessage = "Use a two-letter country code such as GB, or * for every other country.")]
    public string? CountryCode { get; set; }

    /// <summary>A shipping zone (countries, or postcode areas). Give this or <see cref="CountryCode"/>, not both.</summary>
    public Guid? ZoneId { get; set; }
    [Range(0, 100_000_000)] public int MinWeightGrams { get; set; }
    [Range(1, 100_000_000)] public int? MaxWeightGrams { get; set; }
    [Range(0, 1_000_000_000)] public decimal MinGoodsValue { get; set; }
    [Range(0.01, 1_000_000_000)] public decimal? MaxGoodsValue { get; set; }
    [Range(0, 1_000_000)] public decimal Price { get; set; }
    [Range(0, 100)] public decimal PercentOfGoods { get; set; }
    [Range(0, 1_000_000)] public decimal PerKg { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hasCountry = !string.IsNullOrWhiteSpace(CountryCode);
        if (hasCountry == (ZoneId is not null))
            yield return new ValidationResult("Give a country or a zone for each rate, not both and not neither.", [nameof(CountryCode)]);
    }
}

/// <summary>Replaces the whole set of rates of a method. An empty list means the method is not offered anywhere until it has rates.</summary>
public sealed class ManualShippingRatesInput
{
    public List<ManualShippingRateInput> Rates { get; set; } = [];
}

/// <param name="CountryCode">Empty for a rate set by zone (see <paramref name="ZoneId"/>).</param>
public sealed record ManualShippingRateDto(
    Guid Id, string CountryCode, int MinWeightGrams, int? MaxWeightGrams, decimal Price, Guid? ZoneId = null, string? ZoneName = null,
    decimal MinGoodsValue = 0, decimal? MaxGoodsValue = null, decimal PercentOfGoods = 0, decimal PerKg = 0);

/// <summary>The pricing rules, kept apart from the database so they are easy to read and test.</summary>
public static class ManualShippingRates
{
    public const string Fallback = "*";

    /// <summary>
    /// The price for a destination, weight and basket value, or null when no row covers them (the method is then not offered).
    /// A method priced by zone serves only the zones it has rows for. A method priced by country uses the rows for the destination
    /// country when there are any, else the <c>*</c> rows. Within those, the row whose weight band and value band both hold the parcel.
    /// </summary>
    public static decimal? PriceFor(IReadOnlyList<ManualShippingRate> rates, string countryCode, long weightGrams, decimal goodsValue, Guid? zoneId = null)
    {
        IEnumerable<ManualShippingRate> pool;
        if (rates.Any(r => r.ZoneId is not null))
            pool = zoneId is null ? [] : rates.Where(r => r.ZoneId == zoneId);
        else
        {
            var exact = rates.Where(r => string.Equals(r.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase)).ToList();
            pool = exact.Count > 0 ? exact : rates.Where(r => r.CountryCode == Fallback);
        }
        var row = pool.OrderBy(r => r.MinWeightGrams).ThenBy(r => r.MinGoodsValue).FirstOrDefault(r =>
            weightGrams >= r.MinWeightGrams && (r.MaxWeightGrams is null || weightGrams < r.MaxWeightGrams)
            && goodsValue >= r.MinGoodsValue && (r.MaxGoodsValue is null || goodsValue < r.MaxGoodsValue));
        return row is null ? null : Charge(row, weightGrams, goodsValue);
    }

    /// <summary>What one row charges, rounded to the penny the way the order's other figures are.</summary>
    public static decimal Charge(ManualShippingRate row, long weightGrams, decimal goodsValue)
    {
        var overKg = Math.Max(0, weightGrams - row.MinWeightGrams) / 1000m;
        return Math.Round(row.Price + goodsValue * row.PercentOfGoods / 100m + overKg * row.PerKg, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The first problem with a set of rows, or null: a band must end after it starts, a method uses countries or zones, and two rows for the
    /// same destination may not both cover one parcel (their weight bands and their value bands both overlap).
    /// </summary>
    public static string? Problem(IReadOnlyList<ManualShippingRateInput> rates)
    {
        foreach (var r in rates)
        {
            if (r.MaxWeightGrams is { } max && max <= r.MinWeightGrams) return "A weight band must end above where it starts.";
            if (r.MaxGoodsValue is { } top && top <= r.MinGoodsValue) return "A basket value band must end above where it starts.";
        }
        if (rates.Any(r => r.ZoneId is not null) && rates.Any(r => r.ZoneId is null))
            return "A method sets its rates by country or by zone, not both.";
        static bool Overlap(decimal aFrom, decimal? aTo, decimal bFrom, decimal? bTo) => (aTo is null || bFrom < aTo) && (bTo is null || aFrom < bTo);
        foreach (var group in rates.GroupBy(r => r.ZoneId?.ToString() ?? (r.CountryCode ?? "").ToUpperInvariant()))
        {
            var list = group.ToList();
            for (var i = 0; i < list.Count; i++)
                for (var j = i + 1; j < list.Count; j++)
                    if (Overlap(list[i].MinWeightGrams, list[i].MaxWeightGrams, list[j].MinWeightGrams, list[j].MaxWeightGrams)
                        && Overlap(list[i].MinGoodsValue, list[i].MaxGoodsValue, list[j].MinGoodsValue, list[j].MaxGoodsValue))
                        return $"Two rates for {(group.First().ZoneId is null ? group.Key : "one zone")} cover the same weight and basket value.";
        }
        return null;
    }
}

/// <summary>The provider: reads the method's rows and works out the price. It only reads its own table, so it needs no PrepareAsync.</summary>
internal sealed class ManualShippingRateProvider(PiranhaCommerceDbContext db) : IShippingRateProvider
{
    public const string ProviderKey = "manual";

    public string Key => ProviderKey;
    public string Title => "Manual rates";
    public string? SettingsPath(Guid shippingMethodId) => $"/admin/shipping-manual/methods/{shippingMethodId}/rates";

    public async Task<decimal?> PriceAsync(ShippingRateRequest request, CancellationToken ct = default)
    {
        var parcel = request.Parcel;
        var rates = await db.Set<ManualShippingRate>().AsNoTracking().Where(r => r.ShippingMethodId == parcel.ShippingMethodId).ToListAsync(ct);
        if (rates.Count == 0) return null;
        var zone = rates.Any(r => r.ZoneId is not null) ? await ShippingZoneRules.ResolveAsync(db, parcel.CountryCode, parcel.PostalCode, ct) : null;
        return ManualShippingRates.PriceFor(rates, parcel.CountryCode, parcel.WeightGrams, request.GoodsValue, zone);
    }
}

/// <summary>Lets the zone pages count, and protect, the zones these rates use.</summary>
internal sealed class ManualShippingZoneUsage(PiranhaCommerceDbContext db) : IShippingZoneUsage
{
    public async Task<IReadOnlyDictionary<Guid, int>> CountAsync(IReadOnlyCollection<Guid> zoneIds, CancellationToken ct = default) =>
        (await db.Set<ManualShippingRate>().AsNoTracking().Where(r => r.ZoneId != null && zoneIds.Contains(r.ZoneId.Value)).GroupBy(r => r.ZoneId!.Value)
            .Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct)).ToDictionary(x => x.Key, x => x.N);
}

public interface IManualShippingRateService
{
    /// <summary>The method's rate rows. Null when the method does not exist.</summary>
    Task<IReadOnlyList<ManualShippingRateDto>?> GetRatesAsync(Guid shippingMethodId, CancellationToken ct = default);

    /// <summary>
    /// Replaces all the method's rates. Null when the method does not exist; a validation error when rows clash, a zone is unknown, or the
    /// method is priced by another provider.
    /// </summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<IReadOnlyList<ManualShippingRateDto>?> SetRatesAsync(Guid shippingMethodId, ManualShippingRatesInput input, CancellationToken ct = default);
}

internal sealed class ManualShippingRateService(PiranhaCommerceDbContext db) : IManualShippingRateService
{
    public async Task<IReadOnlyList<ManualShippingRateDto>?> GetRatesAsync(Guid shippingMethodId, CancellationToken ct = default)
    {
        if (!await db.Set<ShippingMethod>().AnyAsync(m => m.Id == shippingMethodId, ct)) return null;
        return await db.Set<ManualShippingRate>().AsNoTracking().Where(r => r.ShippingMethodId == shippingMethodId)
            .OrderBy(r => r.CountryCode).ThenBy(r => r.ZoneId).ThenBy(r => r.MinWeightGrams).ThenBy(r => r.MinGoodsValue).ThenBy(r => r.Id)
            .Select(r => new ManualShippingRateDto(r.Id, r.CountryCode ?? "", r.MinWeightGrams, r.MaxWeightGrams, r.Price, r.ZoneId,
                r.ZoneId == null ? null : db.Set<ShippingZone>().Where(z => z.Id == r.ZoneId).Select(z => z.Name).FirstOrDefault(),
                r.MinGoodsValue, r.MaxGoodsValue, r.PercentOfGoods, r.PerKg)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ManualShippingRateDto>?> SetRatesAsync(Guid shippingMethodId, ManualShippingRatesInput input, CancellationToken ct = default)
    {
        if (input.Rates is null || input.Rates.Count > 200) throw new PiranhaCommerceValidationException(nameof(ManualShippingRatesInput.Rates), "Give at most 200 rates.");
        foreach (var r in input.Rates) ModelValidator.ValidateOrThrow(r); // the list is not walked by the validator, so each row is
        if (ManualShippingRates.Problem(input.Rates) is { } problem) throw new PiranhaCommerceValidationException(nameof(ManualShippingRatesInput.Rates), problem);
        var zoneIds = input.Rates.Where(r => r.ZoneId is not null).Select(r => r.ZoneId!.Value).Distinct().ToList();
        if (zoneIds.Count > 0 && await db.Set<ShippingZone>().CountAsync(z => zoneIds.Contains(z.Id), ct) != zoneIds.Count)
            throw new PiranhaCommerceValidationException(nameof(ManualShippingRatesInput.Rates), "One of the zones does not exist.");
        var provider = await db.Set<ShippingMethod>().AsNoTracking().Where(m => m.Id == shippingMethodId).Select(m => m.Provider).FirstOrDefaultAsync(ct);
        if (provider is null) return null;
        if (!string.Equals(provider, ManualShippingRateProvider.ProviderKey, StringComparison.OrdinalIgnoreCase))
            throw new PiranhaCommerceValidationException(nameof(ManualShippingRatesInput.Rates), "This method is priced by another shipping provider, not by manual rates.");

        var strategy = db.Database.CreateExecutionStrategy();
        var found = await strategy.ExecuteInTransactionAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                // Touch the method row first: two simultaneous replacements then run one after the other instead of mixing their rows.
                var touched = await db.Set<ShippingMethod>().Where(m => m.Id == shippingMethodId).ExecuteUpdateAsync(s => s.SetProperty(m => m.UpdatedUtc, (DateTimeOffset?)DateTimeOffset.UtcNow), token);
                if (touched == 0) return false;
                await db.DeleteTrackedAsync<ManualShippingRate>(r => r.ShippingMethodId == shippingMethodId, token);
                foreach (var r in input.Rates)
                    db.Add(new ManualShippingRate
                    {
                        ShippingMethodId = shippingMethodId, CountryCode = r.ZoneId is null ? r.CountryCode!.ToUpperInvariant() : null, ZoneId = r.ZoneId,
                        MinWeightGrams = r.MinWeightGrams, MaxWeightGrams = r.MaxWeightGrams, MinGoodsValue = r.MinGoodsValue, MaxGoodsValue = r.MaxGoodsValue,
                        Price = r.Price, PercentOfGoods = r.PercentOfGoods, PerKg = r.PerKg,
                    });
                await db.SaveChangesAsync(token);
                return true;
            },
            async token => await db.Set<ManualShippingRate>().AsNoTracking().CountAsync(r => r.ShippingMethodId == shippingMethodId, token) == input.Rates.Count,
            ct);
        return found ? await GetRatesAsync(shippingMethodId, ct) : null;
    }
}

internal sealed class ManualShippingEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var rates = api.MapGroup("/shipping-manual/methods/{id:guid}/rates").WithTags("Shipping").RequirePermission(Permissions.Access);
        rates.MapGet("/", async (Guid id, IManualShippingRateService svc, CancellationToken ct) =>
            await svc.GetRatesAsync(id, ct) is { } r ? Results.Ok(r) : Results.NotFound());
        rates.MapPut("/", async (Guid id, ManualShippingRatesInput input, IManualShippingRateService svc, CancellationToken ct) =>
                await svc.SetRatesAsync(id, input, ct) is { } r ? Results.Ok(r) : Results.NotFound())
            .RequirePermission(Permissions.SettingsManage);
    }
}

internal sealed class ManualShippingModelContributor : IModelContributor
{
    public void OnModelCreating(ModelBuilder b) => b.Entity<ManualShippingRate>(e =>
    {
        // The table kept its name (and schema) from when these rates were part of the online store package.
        e.ToTable("ShippingRate", "ecom");
        e.Property(r => r.CountryCode).HasMaxLength(2);
        e.Property(r => r.Price).HasPrecision(18, 4);
        e.Property(r => r.MinGoodsValue).HasPrecision(18, 4);
        e.Property(r => r.MaxGoodsValue).HasPrecision(18, 4);
        e.Property(r => r.PercentOfGoods).HasPrecision(9, 4);
        e.Property(r => r.PerKg).HasPrecision(18, 4);
        e.HasIndex(r => new { r.ShippingMethodId, r.CountryCode });
        e.HasIndex(r => r.ZoneId);
        e.HasOne<ShippingMethod>().WithMany().HasForeignKey(r => r.ShippingMethodId).OnDelete(DeleteBehavior.Cascade);
        // A zone that rates use cannot be deleted from under them: that would change which methods are offered.
        e.HasOne<ShippingZone>().WithMany().HasForeignKey(r => r.ZoneId).OnDelete(DeleteBehavior.Restrict);
    });
}

/// <summary>Manual shipping rates: a fixed price, or rates by destination, weight and basket value. Add the admin package for its pages.</summary>
public sealed class ManualShippingPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Shipping.Manual", "Manual shipping rates", "0.1.0", "Shipping priced from your own table of rates.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new EcommercePlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IModelContributor, ManualShippingModelContributor>();
        services.AddShippingRateProvider<ManualShippingRateProvider>();
        services.AddScoped<IShippingZoneUsage, ManualShippingZoneUsage>();
        services.AddScoped<IManualShippingRateService, ManualShippingRateService>();
        services.AddSingleton<IApiEndpointContributor, ManualShippingEndpoints>();
    }
}
