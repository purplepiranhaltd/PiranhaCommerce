namespace PiranhaCommerce.IntegrationTests;

public sealed class VerifiedEmailFactory : PiranhaCommerceFactory
{
    protected override IReadOnlyDictionary<string, string?> ExtraSettings => new Dictionary<string, string?> { ["PiranhaCommerce:Customers:RequireVerifiedEmail"] = "true" };
}
