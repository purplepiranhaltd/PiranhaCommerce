namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A way of taking money. Today a provider only names itself: recording a payment is something staff (or a gateway plugin's webhook)
/// does through <see cref="IPaymentService"/>. A gateway plugin registers one of these and calls the service when its gateway confirms.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>Short stable id stored on every payment, e.g. "manual", "stripe".</summary>
    string Name { get; }
    string DisplayName { get; }
}
