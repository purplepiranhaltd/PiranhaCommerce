using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Runs the alerter now and then. Off when <see cref="EcommerceOptions.LowStockAlertPollSeconds"/> is 0 (or no level is set).</summary>
internal sealed class LowStockAlertBackgroundService(IServiceScopeFactory scopes, IOptions<EcommerceOptions> options, ILogger<LowStockAlertBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (options.Value.LowStockAlertPollSeconds <= 0 || options.Value.LowStockAlertLevel is null) return;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken); // let the host finish starting (and migrations run) first
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var told = await scope.ServiceProvider.GetRequiredService<ILowStockAlerter>().RunOnceAsync(stoppingToken);
                    if (told > 0) logger.LogInformation("Told the alert address about {Count} low stock products.", told);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                catch (Exception ex) { logger.LogWarning(ex, "Checking for low stock failed; it will be tried again."); }
                await Task.Delay(TimeSpan.FromSeconds(options.Value.LowStockAlertPollSeconds), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { /* shutting down */ }
    }
}
