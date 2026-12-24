namespace PiranhaCommerce.Ecommerce;

public sealed record PaymentProviderDto(string Name, string DisplayName, bool IsGateway = false, bool CanRefund = false);
