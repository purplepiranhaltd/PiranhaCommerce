using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Removes abandoned baskets now and then. Off when <see cref="EcommerceOptions.AbandonedBasketDays"/> is 0.</summary>
internal sealed class BasketHousekeepingService(IServiceScopeFactory scopes, IOptions<EcommerceOptions> options, ILogger<BasketHousekeepingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Not at the very start: let the host finish starting (and migrations run) first.
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                var days = options.Value.AbandonedBasketDays;
                if (days > 0)
                {
                    try
                    {
                        await using var scope = scopes.CreateAsyncScope();
                        var removed = await scope.ServiceProvider.GetRequiredService<IBasketHousekeeper>().RemoveAbandonedAsync(TimeSpan.FromDays(days), stoppingToken);
                        if (removed > 0) logger.LogInformation("Removed {Count} abandoned baskets.", removed);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                    catch (Exception ex) { logger.LogWarning(ex, "Removing abandoned baskets failed; it will be tried again."); }
                }
                await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { /* shutting down */ }
    }
}
