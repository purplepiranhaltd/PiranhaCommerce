using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Tax.Manual;

// This package is also the worked example for writing a tax provider of your own. The parts, in the order you would write them:
//   1. Your own data (here, a rate per tax class per country), mapped by an IModelContributor. The host's migrations pick it up.
//   2. The provider: ITaxProvider, which answers "what tax is due on these amounts".
//   3. A service and API endpoints for staff to set it up, guarded by permissions.
//   4. A plugin class that registers them all (and, in PiranhaCommerce.Tax.Manual.Admin, an admin page).
// A provider that asks an outside service also implements PrepareAsync: see ITaxProvider.

/// <summary>
/// Tax charged on top of the price (prices are tax-exclusive) for one <see cref="TaxClass"/>, by the country the order ships to.
/// <see cref="CountryCode"/> "*" is the fallback for countries without a rule of their own for that class. A class with no rule
/// for the country (and no fallback) is not taxed there.
/// </summary>
[Audited]
public class TaxRule : AuditableEntity
{
    public const string Fallback = "*";

    public Guid TaxClassId { get; set; } = TaxClasses.StandardId;
    public required string CountryCode { get; set; }
    public required string Name { get; set; }
    /// <summary>Percent, e.g. 20 for 20%.</summary>
    public decimal Rate { get; set; }
}

public sealed class TaxRuleInput
{
    /// <summary>The class the rule is for. Empty means the default class.</summary>
    public Guid? TaxClassId { get; set; }
    [Required, RegularExpression(@"^(\*|[A-Za-z]{2})$", ErrorMessage = "Use a two-letter country code such as GB, or * for every other country.")]
    public string CountryCode { get; set; } = "";
    [Required, StringLength(50, MinimumLength = 1)] public string Name { get; set; } = "";
    [Range(0, 100)] public decimal Rate { get; set; }
}

public sealed record TaxRuleDto(Guid Id, string CountryCode, string Name, decimal Rate, Guid TaxClassId, string? TaxClassName);

/// <summary>The pricing rules, kept apart from the database so they are easy to read and test.</summary>
public static class ManualTaxRates
{
    /// <summary>The class's rule for the country, else its fallback rule, else none (not taxed).</summary>
    public static TaxRule? RuleFor(IEnumerable<TaxRule> rules, Guid taxClassId, string countryCode)
    {
        var list = rules.Where(r => r.TaxClassId == taxClassId).ToList();
        return list.FirstOrDefault(r => string.Equals(r.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase))
               ?? list.FirstOrDefault(r => r.CountryCode == TaxRule.Fallback);
    }

    /// <summary>Each line, and shipping (at the default class's rate), rounded to the penny on its own.</summary>
    public static TaxResult Calculate(IReadOnlyList<TaxRule> rules, TaxRequest request)
    {
        TaxedAmount Apply(decimal net, Guid classId) =>
            RuleFor(rules, classId, request.CountryCode) is { } rule
                ? new TaxedAmount(Math.Round(net * rule.Rate / 100m, 2, MidpointRounding.AwayFromZero), rule.Name, rule.Rate)
                : new TaxedAmount(0m, null, 0m);
        return new TaxResult(request.Lines.Select(l => Apply(l.Amount, l.TaxClassId)).ToList(), Apply(request.ShippingAmount, request.DefaultTaxClassId));
    }
}

/// <summary>The provider: reads the rate table. It only reads its own table, so it needs no PrepareAsync.</summary>
internal sealed class ManualTaxProvider(PiranhaCommerceDbContext db, IEnumerable<AdminPageAssembly> adminPages) : ITaxProvider
{
    public string Key => "manual";
    public string Title => "Manual rates";
    // The page is in the admin package: without it there is nothing to link to.
    public string? SettingsPath => adminPages.Any(p => p.Assembly.GetName().Name == "PiranhaCommerce.Tax.Manual.Admin") ? "/admin/tax-manual/rates" : null;

    public async Task<TaxResult?> CalculateAsync(TaxRequest request, object? prepared, CancellationToken ct = default) =>
        ManualTaxRates.Calculate(await db.Set<TaxRule>().AsNoTracking().ToListAsync(ct), request);

    public async Task<IReadOnlyDictionary<Guid, decimal>> RatesAsync(string countryCode, IReadOnlyCollection<Guid> taxClassIds, CancellationToken ct = default)
    {
        var rules = await db.Set<TaxRule>().AsNoTracking().ToListAsync(ct);
        return taxClassIds.Distinct().ToDictionary(id => id, id => ManualTaxRates.RuleFor(rules, id, countryCode)?.Rate ?? 0m);
    }
}

/// <summary>Stops a tax class that rates use from being deleted.</summary>
internal sealed class ManualTaxClassUsage(PiranhaCommerceDbContext db) : ITaxClassUsage
{
    public Task<bool> IsUsedAsync(Guid taxClassId, CancellationToken ct = default) => db.Set<TaxRule>().AnyAsync(r => r.TaxClassId == taxClassId, ct);
}

public interface ITaxRateService
{
    Task<IReadOnlyList<TaxRuleDto>> ListAsync(CancellationToken ct = default);
    /// <summary>Validation error when the class already has a rule for that country.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxRuleDto> CreateAsync(TaxRuleInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxRuleDto?> UpdateAsync(Guid id, TaxRuleInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}

internal sealed class TaxRateService(PiranhaCommerceDbContext db) : ITaxRateService
{
    public async Task<IReadOnlyList<TaxRuleDto>> ListAsync(CancellationToken ct = default)
    {
        var names = await db.Set<TaxClass>().AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var rules = await db.Set<TaxRule>().AsNoTracking().OrderBy(r => r.CountryCode).ThenBy(r => r.Name).ToListAsync(ct);
        return rules.Select(r => ToDto(r, names.GetValueOrDefault(r.TaxClassId)))
            .OrderBy(r => r.TaxClassName).ThenBy(r => r.CountryCode).ToList();
    }

    public async Task<TaxRuleDto> CreateAsync(TaxRuleInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var classId = await ResolveClassAsync(input.TaxClassId, ct);
        var rule = new TaxRule { TaxClassId = classId, CountryCode = Normalize(input.CountryCode), Name = input.Name.Trim(), Rate = input.Rate };
        db.Add(rule);
        await SaveUniqueAsync(ct);
        return ToDto(rule, await ClassNameAsync(classId, ct));
    }

    public async Task<TaxRuleDto?> UpdateAsync(Guid id, TaxRuleInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var rule = await db.Set<TaxRule>().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule is null) return null;
        rule.TaxClassId = await ResolveClassAsync(input.TaxClassId, ct);
        rule.CountryCode = Normalize(input.CountryCode); rule.Name = input.Name.Trim(); rule.Rate = input.Rate;
        rule.UpdatedUtc = DateTimeOffset.UtcNow;
        await SaveUniqueAsync(ct);
        return ToDto(rule, await ClassNameAsync(rule.TaxClassId, ct));
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        => await db.DeleteTrackedAsync<TaxRule>(r => r.Id == id, ct) > 0;

    /// <summary>A given class must exist; none means the default class.</summary>
    private async Task<Guid> ResolveClassAsync(Guid? requested, CancellationToken ct)
    {
        if (requested is { } id)
        {
            if (!await db.Set<TaxClass>().AnyAsync(c => c.Id == id, ct))
                throw new PiranhaCommerceValidationException(nameof(TaxRuleInput.TaxClassId), "That tax class does not exist.");
            return id;
        }
        var def = await db.Set<TaxClass>().AsNoTracking().Where(c => c.IsDefault).OrderBy(c => c.Id).Select(c => c.Id).FirstOrDefaultAsync(ct);
        return def == Guid.Empty ? TaxClasses.StandardId : def;
    }

    private Task<string?> ClassNameAsync(Guid id, CancellationToken ct)
        => db.Set<TaxClass>().AsNoTracking().Where(c => c.Id == id).Select(c => (string?)c.Name).FirstOrDefaultAsync(ct);

    private async Task SaveUniqueAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new PiranhaCommerceValidationException(nameof(TaxRuleInput.CountryCode), "That tax class already has a rule for that country.");
        }
    }

    private static string Normalize(string code) => code == TaxRule.Fallback ? code : code.Trim().ToUpperInvariant();
    private static TaxRuleDto ToDto(TaxRule r, string? className) => new(r.Id, r.CountryCode, r.Name, r.Rate, r.TaxClassId, className);
}

internal sealed class ManualTaxEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var tax = api.MapGroup("/tax-manual/rates").WithTags("Tax").RequirePermission(Permissions.Access);

        tax.MapGet("/", async (ITaxRateService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(ct)));

        tax.MapPost("/", async (TaxRuleInput input, ITaxRateService svc, CancellationToken ct) =>
            {
                var r = await svc.CreateAsync(input, ct);
                return Results.Created($"/api/v1/tax-manual/rates/{r.Id}", r);
            })
            .RequirePermission(Permissions.SettingsManage);

        tax.MapPut("/{id:guid}", async (Guid id, TaxRuleInput input, ITaxRateService svc, CancellationToken ct) =>
                await svc.UpdateAsync(id, input, ct) is { } r ? Results.Ok(r) : Results.NotFound())
            .RequirePermission(Permissions.SettingsManage);

        tax.MapDelete("/{id:guid}", async (Guid id, ITaxRateService svc, CancellationToken ct) =>
                await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(Permissions.SettingsManage);
    }
}

internal sealed class ManualTaxModelContributor : IModelContributor
{
    public void OnModelCreating(ModelBuilder b) => b.Entity<TaxRule>(e =>
    {
        // The table kept its name (and schema) from when these rates were part of the online store package.
        e.ToTable("TaxRule", "ecom");
        e.HasIndex(r => new { r.TaxClassId, r.CountryCode }).IsUnique(); // one rule per class per country
        e.HasOne<TaxClass>().WithMany().HasForeignKey(r => r.TaxClassId).OnDelete(DeleteBehavior.Restrict);
        e.Property(r => r.CountryCode).HasMaxLength(2);
        e.Property(r => r.Name).HasMaxLength(50);
        e.Property(r => r.Rate).HasPrecision(9, 4);
    });
}

/// <summary>Tax worked out from a table of rates per tax class and country. Add the admin package for its page.</summary>
public sealed class ManualTaxPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Tax.Manual", "Manual tax rates", "0.1.0", "Tax from your own table of rates.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new EcommercePlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IModelContributor, ManualTaxModelContributor>();
        services.AddTaxProvider<ManualTaxProvider>();
        services.AddScoped<ITaxClassUsage, ManualTaxClassUsage>();
        services.AddScoped<ITaxRateService, TaxRateService>();
        services.AddSingleton<IApiEndpointContributor, ManualTaxEndpoints>();
    }
}
