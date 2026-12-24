using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Stops the host starting without a tax provider, or with more than one.</summary>
internal sealed class TaxProviderCheck(IServiceScopeFactory scopes) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        TaxProviders.Single(scope.ServiceProvider.GetServices<ITaxProvider>());
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
