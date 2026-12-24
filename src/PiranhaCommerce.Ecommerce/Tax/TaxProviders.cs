using System.Data.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Ecommerce;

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
