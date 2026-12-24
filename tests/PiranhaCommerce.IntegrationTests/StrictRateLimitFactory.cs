namespace PiranhaCommerce.IntegrationTests;

/// <summary>A host that allows only 5 sign-in attempts a minute per client.</summary>
public sealed class StrictRateLimitFactory : PiranhaCommerceFactory
{
    protected override int SignInAttempts => 5;
}
