using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Prices the shipping methods that name it: a table of rates kept in the shop (the manual package), or a carrier's own service.
/// Register one with <see cref="ShippingRateProviderExtensions.AddShippingRateProvider{T}"/>. Each shipping method names its
/// provider by <see cref="Key"/>; the method's name, "free over" amount and free-shipping discounts are applied by the shop on top
/// of what the provider charges, so a provider only answers "what would this method cost for this parcel".
/// </summary>
/// <remarks>
/// <para>
/// Providers are scoped: they may take the database context and other scoped services. Each <see cref="PrepareAsync"/> call is made on a
/// provider in a scope of its own (so that the options can be asked for at the same time, and a slow carrier can be left behind), and the price
/// is then asked of another instance. So keep nothing on the instance between the two calls: hand everything <see cref="PriceAsync"/> needs back from Prepare.
/// Prepare is given a time limit (<c>PiranhaCommerce:Ecommerce:ShippingQuoteTimeoutSeconds</c>, 10 seconds by default); past it the method is left out.
/// </para>
/// <para>
/// <see cref="PriceAsync"/> is called <b>inside the checkout transaction</b>, so it must not call another service over the network:
/// while it waited, the basket, the stock and the promotion counters would stay locked. A provider that has to ask a carrier does that
/// in <see cref="PrepareAsync"/>, which runs first, outside the transaction, and returns what it learned (rates, a quote id); that comes
/// back as <see cref="ShippingRateRequest.Prepared"/>. A provider that only reads its own tables (like the manual one) needs no Prepare.
/// </para>
/// </remarks>
public interface IShippingRateProvider
{
    /// <summary>Stored on each shipping method that uses this provider, so never change it once released. For example "manual" or "royal-mail".</summary>
    string Key { get; }

    /// <summary>Shown to staff when they choose a provider for a method.</summary>
    string Title { get; }

    /// <summary>The admin page where staff set this method's prices, or null when there is nothing to set.</summary>
    string? SettingsPath(Guid shippingMethodId) => null;

    /// <summary>
    /// Called before the price is needed, outside any transaction: ask a carrier here. What it returns is handed back to
    /// <see cref="PriceAsync"/>. Return null when there is nothing to keep. Throwing is treated as the method not being available.
    /// </summary>
    Task<object?> PrepareAsync(ShippingParcel parcel, CancellationToken ct = default) => Task.FromResult<object?>(null);

    /// <summary>
    /// What the method costs for this parcel, before tax and before any "free over" or free-shipping discount. Null when the method
    /// does not serve it (a destination or weight it does not cover): the method is then left out of the options and refused at checkout.
    /// </summary>
    Task<decimal?> PriceAsync(ShippingRateRequest request, CancellationToken ct = default);
}

/// <summary>What is being sent and where.</summary>
/// <param name="ShippingMethodId">The method being priced, for a provider that keeps settings per method.</param>
/// <param name="CountryCode">Two letters, upper case.</param>
/// <param name="PostalCode">As the buyer typed it; null when not given yet.</param>
/// <param name="WeightGrams">The whole parcel: each product's weight times its quantity (a product with no weight counts as nothing).</param>
/// <param name="Currency">The shop's currency, which the price is in.</param>
public sealed record ShippingParcel(
    Guid ShippingMethodId, string CountryCode, string? PostalCode, long WeightGrams, IReadOnlyList<ShippingParcelLine> Lines, string Currency);

/// <param name="WeightGrams">One item's weight; null when the product has none set.</param>
public sealed record ShippingParcelLine(Guid ProductId, int Quantity, int? WeightGrams);

/// <param name="GoodsValue">What the buyer pays for the goods after discounts, before shipping and tax.</param>
/// <param name="Prepared">What this provider's <see cref="IShippingRateProvider.PrepareAsync"/> returned (it may be from a moment earlier).</param>
public sealed record ShippingRateRequest(ShippingParcel Parcel, decimal GoodsValue, object? Prepared = null);

/// <summary>A provider a staff member can choose for a shipping method.</summary>
public sealed record ShippingProviderDto(string Key, string Title);

public static class ShippingRateProviderExtensions
{
    /// <summary>Adds a shipping rate provider (scoped). Each provider's <see cref="IShippingRateProvider.Key"/> must be different.</summary>
    public static IServiceCollection AddShippingRateProvider<T>(this IServiceCollection services) where T : class, IShippingRateProvider
    {
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IShippingRateProvider, T>());
        return services;
    }
}

/// <summary>Finds providers and asks them, the same way for the quote, the shipping options and checkout.</summary>
internal static class ShippingProviders
{
    public static IShippingRateProvider? Find(IEnumerable<IShippingRateProvider> providers, string key) =>
        providers.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>Prepare and price in one go, for a quote (no transaction is open). Null when the method does not serve the parcel.</summary>
    public static async Task<decimal?> QuoteAsync(IServiceScopeFactory scopes, IShippingRateProvider provider, ShippingParcel parcel, decimal goodsValue, TimeSpan limit, CancellationToken ct)
    {
        var prepared = await PrepareAsync(scopes, provider.Key, parcel, limit, ct);
        if (prepared is Failed) return null;
        return await provider.PriceAsync(new ShippingRateRequest(parcel, goodsValue, prepared), ct);
    }

    /// <summary>
    /// The provider's preparation, or <see cref="Failed"/> when it threw or took longer than <paramref name="limit"/> (the method is then
    /// not available). Only the caller's own cancellation is passed on. It runs in a scope of its own: a provider given up on may still be
    /// using its database context, which must not be the one the caller asks its next question of.
    /// </summary>
    public static async Task<object?> PrepareAsync(IServiceScopeFactory scopes, string key, ShippingParcel parcel, TimeSpan limit, CancellationToken ct)
    {
        using var timer = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timer.CancelAfter(limit);
        var token = timer.Token;
        try { return await InScopeAsync().WaitAsync(token); } // WaitAsync: a provider that ignores the token is not waited for
        catch (Exception) when (!ct.IsCancellationRequested) { return Failed.Instance; }

        // The scope closes when the provider finishes, which may be after the caller has stopped waiting.
        async Task<object?> InScopeAsync()
        {
            await using var scope = scopes.CreateAsyncScope();
            var provider = Find(scope.ServiceProvider.GetServices<IShippingRateProvider>(), key);
            return provider is null ? Failed.Instance : await provider.PrepareAsync(parcel, token);
        }
    }

    /// <summary>
    /// Prepares several methods at once, so a page of options waits for the slowest carrier rather than all of them in turn. Each runs in a
    /// scope of its own (providers are scoped and may use the database context, which cannot be shared between calls running together); the
    /// results are in the order given.
    /// </summary>
    public static Task<object?[]> PrepareAllAsync(IServiceScopeFactory scopes, IReadOnlyList<(string Provider, ShippingParcel Parcel)> work, TimeSpan limit, CancellationToken ct) =>
        Task.WhenAll(work.Select(w => PrepareAsync(scopes, w.Provider, w.Parcel, limit, ct)));

    public sealed class Failed
    {
        public static readonly Failed Instance = new();
        private Failed() { }
    }
}
