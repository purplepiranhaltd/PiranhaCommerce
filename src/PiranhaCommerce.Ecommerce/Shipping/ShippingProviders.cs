using Microsoft.Extensions.DependencyInjection;

namespace PiranhaCommerce.Ecommerce;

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
