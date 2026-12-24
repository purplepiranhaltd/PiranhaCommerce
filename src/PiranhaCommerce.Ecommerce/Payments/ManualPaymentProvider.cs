namespace PiranhaCommerce.Ecommerce;

/// <summary>Money handled outside the system: cash, bank transfer, a card terminal, a cheque.</summary>
internal sealed class ManualPaymentProvider : IPaymentProvider
{
    public string Name => "manual";
    public string DisplayName => "Manual (cash, bank transfer, card terminal)";
}
