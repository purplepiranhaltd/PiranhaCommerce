using System.Data.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Works out the tax on a basket or order: rates kept in the shop (the manual package), rules of your own, or an outside tax service.
/// Register one with <see cref="TaxProviderExtensions.AddTaxProvider{T}"/>. A shop has exactly one; it will not start with none or with two,
/// so tax is never silently left off. The shop works out discounts, shipping and the totals; the provider only answers "what tax is due on these amounts".
/// </summary>
/// <remarks>
/// <para>
/// <see cref="CalculateAsync"/> is called <b>inside the checkout transaction</b>, so it must not call another service over the network.
/// A provider that has to do that does it in <see cref="PrepareAsync"/>, which runs first, outside the transaction, and returns what it
/// learned; that comes back as the <c>prepared</c> argument. <see cref="PrepareAsync"/> and <see cref="RatesAsync"/> each run in a scope of
/// their own, on a provider instance of their own, so pass anything on through <c>prepared</c>, never through fields. At checkout the shop refuses the order (the buyer tries again) if what is being
/// bought changed between the two calls, so figures worked out in Prepare always belong to the order they are put on.
/// </para>
/// <para>
/// A provider that throws, takes too long (<c>PiranhaCommerce:Ecommerce:TaxQuoteTimeoutSeconds</c>, 10 seconds by default) or answers with
/// figures that make no sense stops the quote or the order. The shop never charges zero tax instead. <see cref="CalculateAsync"/> runs on
/// the checkout's own database connection, so the shop cannot walk away from it: it must pass its cancellation token to everything it waits for,
/// which is how the limit reaches it. A database error from
/// <see cref="CalculateAsync"/> is not turned into a refusal: it is passed on, so that the checkout's retry can try the order again.
/// </para>
/// </remarks>
public interface ITaxProvider
{
    /// <summary>A short name that does not change once released, for example "manual".</summary>
    string Key { get; }

    /// <summary>Shown to staff on the Tax page.</summary>
    string Title { get; }

    /// <summary>The admin page where staff set this provider up, or null when there is nothing to set.</summary>
    string? SettingsPath => null;

    /// <summary>Called before the figures are needed, outside any transaction: ask an outside service here. Return null when there is nothing to keep.</summary>
    Task<object?> PrepareAsync(TaxRequest request, CancellationToken ct = default) => Task.FromResult<object?>(null);

    /// <summary>The tax for each line (in the order given) and for shipping. Null when this provider cannot tax the sale, which then cannot be made.</summary>
    Task<TaxResult?> CalculateAsync(TaxRequest request, object? prepared, CancellationToken ct = default);

    /// <summary>
    /// The percentage each tax class is charged at in a country, for showing prices with tax. It is a guide only: orders use
    /// <see cref="CalculateAsync"/>. Leave a class out when there is no single rate for it, and no price with tax is shown for those goods.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, decimal>> RatesAsync(string countryCode, IReadOnlyCollection<Guid> taxClassIds, CancellationToken ct = default);
}

/// <summary>What is being sold and where it is going.</summary>
/// <param name="CountryCode">Two letters, upper case.</param>
/// <param name="PostalCode">As the buyer typed it; null when not given.</param>
/// <param name="CustomerId">The buyer's account, when signed in (for exemptions).</param>
/// <param name="Lines">One per product, ordered by product.</param>
/// <param name="ShippingAmount">What is charged for shipping, before tax.</param>
/// <param name="DefaultTaxClassId">The store's default class, which shipping is usually taxed as.</param>
public sealed record TaxRequest(
    string CountryCode, string? PostalCode, string Currency, Guid? CustomerId, IReadOnlyList<TaxRequestLine> Lines, decimal ShippingAmount, Guid DefaultTaxClassId)
{
    /// <summary>Whether two requests ask about the same sale.</summary>
    internal bool SameSaleAs(TaxRequest other) =>
        CountryCode == other.CountryCode && PostalCode == other.PostalCode && Currency == other.Currency && CustomerId == other.CustomerId
        && ShippingAmount == other.ShippingAmount && DefaultTaxClassId == other.DefaultTaxClassId && Lines.SequenceEqual(other.Lines);
}

/// <param name="TaxClassId">The product's class, or the default class when it has none.</param>
/// <param name="Amount">The line after its share of any discount, before tax.</param>
public sealed record TaxRequestLine(Guid ProductId, int Quantity, Guid TaxClassId, decimal Amount);

/// <param name="Name">What the tax is called on the order ("VAT"). Null when nothing is charged and there is no rate to show.</param>
/// <param name="Rate">Percent, e.g. 20 for 20%.</param>
public sealed record TaxedAmount(decimal Amount, string? Name, decimal Rate);

/// <param name="Lines">Tax per line, in the order of <see cref="TaxRequest.Lines"/>.</param>
public sealed record TaxResult(IReadOnlyList<TaxedAmount> Lines, TaxedAmount Shipping);

/// <summary>The active tax provider, for the Tax page.</summary>
public sealed record TaxProviderDto(string Key, string Title, string? SettingsPath);

public static class TaxProviderExtensions
{
    /// <summary>Adds the shop's tax provider (scoped). A shop has exactly one.</summary>
    public static IServiceCollection AddTaxProvider<T>(this IServiceCollection services) where T : class, ITaxProvider
    {
        services.TryAddEnumerable(ServiceDescriptor.Scoped<ITaxProvider, T>());
        return services;
    }
}

/// <summary>Stops the host starting without a tax provider, or with more than one.</summary>
internal sealed class TaxProviderCheck(IServiceScopeFactory scopes) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        TaxProviders.Single(scope.ServiceProvider.GetServices<ITaxProvider>());
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>Asks the provider, the same way for the quote and checkout.</summary>
internal static class TaxProviders
{
    public static ITaxProvider Single(IEnumerable<ITaxProvider> providers)
    {
        var all = providers.ToList();
        return all.Count switch
        {
            1 => all[0],
            0 => throw new InvalidOperationException("No tax provider is installed. Add one plugin that has one, for example AddPlugin<ManualTaxPlugin>() from the PiranhaCommerce.Tax.Manual package."),
            _ => throw new InvalidOperationException($"A shop has one tax provider, but {all.Count} are installed: {string.Join(", ", all.Select(p => p.Key))}. Remove all but one."),
        };
    }

    public static PiranhaCommerceValidationException Failure() =>
        new("CountryCode", "Tax could not be worked out for this sale just now. Try again.");

    /// <summary>
    /// Asks the provider in a scope of its own, for no longer than <paramref name="limit"/>. A provider that ignores the limit is left
    /// behind; because it has its own database context, what it is still doing cannot collide with the caller's next query.
    /// </summary>
    public static async Task<T> AskAsideAsync<T>(IServiceScopeFactory scopes, TimeSpan limit, Func<ITaxProvider, CancellationToken, Task<T>> ask, CancellationToken ct)
    {
        using var timer = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timer.CancelAfter(limit);
        var token = timer.Token;
        return await InScopeAsync().WaitAsync(token);

        // The scope closes when the provider finishes, which may be after the caller has stopped waiting.
        async Task<T> InScopeAsync()
        {
            await using var scope = scopes.CreateAsyncScope();
            return await ask(Single(scope.ServiceProvider.GetServices<ITaxProvider>()), token);
        }
    }

    /// <summary>The provider's preparation, or <see cref="Failed"/> when it threw or was too slow.</summary>
    public static async Task<object?> PrepareAsync(IServiceScopeFactory scopes, ITaxProvider provider, TaxRequest request, TimeSpan limit, ILogger logger, CancellationToken ct)
    {
        try { return await AskAsideAsync(scopes, limit, (aside, token) => aside.PrepareAsync(request, token), ct); }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // The type only: a message could repeat the buyer's postcode.
            logger.LogWarning("Tax provider {Provider} could not prepare ({Reason}).", provider.Key, ex.GetType().Name);
            return Failed.Instance;
        }
    }

    /// <summary>The provider's figures, checked and rounded to the penny. Throws the buyer-facing error when there are none to trust.</summary>
    public static async Task<TaxResult> CalculateAsync(ITaxProvider provider, TaxRequest request, object? prepared, TimeSpan limit, ILogger logger, CancellationToken ct)
    {
        if (prepared is Failed) throw Failure();
        TaxResult? result;
        // No WaitAsync here, unlike the calls made aside: this one shares the caller's database context, which must not be used again while it runs.
        using var timer = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timer.CancelAfter(limit);
        try { result = await provider.CalculateAsync(request, prepared, timer.Token); }
        // A database error is not the provider refusing: passed on, a deadlock or a dropped connection gets the checkout tried again.
        // Once the limit has passed, whatever came back (a cancelled query can surface as a database error) is the provider being too slow.
        catch (Exception ex) when (!ct.IsCancellationRequested && (timer.IsCancellationRequested || !IsDatabaseFailure(ex)))
        {
            logger.LogWarning("Tax provider {Provider} could not work out tax ({Reason}).", provider.Key, ex.GetType().Name);
            throw Failure();
        }
        if (timer.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            logger.LogWarning("Tax provider {Provider} took too long to work out tax.", provider.Key);
            throw Failure();
        }
        if (result is null) throw Failure();
        if (result.Lines.Count != request.Lines.Count || !result.Lines.Append(result.Shipping).All(Sensible))
        {
            logger.LogWarning("Tax provider {Provider} gave figures that cannot be used.", provider.Key);
            throw Failure();
        }
        return new TaxResult(result.Lines.Select(Rounded).ToList(), Rounded(result.Shipping));

        static bool Sensible(TaxedAmount? t) =>
            t is { Amount: >= 0, Rate: >= 0 and <= 1000 } && t.Name is not { Length: 0 or > 50 } && (t.Amount == 0 || t.Name is not null);
        static TaxedAmount Rounded(TaxedAmount t) => t with { Amount = Math.Round(t.Amount, 2, MidpointRounding.AwayFromZero) };
    }

    private static bool IsDatabaseFailure(Exception? ex)
    {
        for (; ex is not null; ex = ex.InnerException)
            if (ex is DbException) return true;
        return false;
    }

    public sealed class Failed
    {
        public static readonly Failed Instance = new();
        private Failed() { }
    }
}
