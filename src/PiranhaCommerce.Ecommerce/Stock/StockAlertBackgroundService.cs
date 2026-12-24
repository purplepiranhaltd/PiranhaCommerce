using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Runs the notifier now and then. Off when <see cref="EcommerceOptions.StockAlertPollSeconds"/> is 0.</summary>
internal sealed class StockAlertBackgroundService(IServiceScopeFactory scopes, IOptions<EcommerceOptions> options, ILogger<StockAlertBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (options.Value.StockAlertPollSeconds <= 0) return;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); // let the host finish starting (and migrations run) first
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var sent = await scope.ServiceProvider.GetRequiredService<IStockAlertNotifier>().RunOnceAsync(stoppingToken);
                    if (sent > 0) logger.LogInformation("Sent {Count} back-in-stock emails.", sent);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                catch (Exception ex) { logger.LogWarning(ex, "Checking for back-in-stock products failed; it will be tried again."); }
                await Task.Delay(TimeSpan.FromSeconds(options.Value.StockAlertPollSeconds), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { /* shutting down */ }
    }
}
