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
