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
