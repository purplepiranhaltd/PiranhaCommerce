using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Cancels unpaid orders after <see cref="EcommerceOptions.UnpaidOrderHours"/>. Off when that is 0.</summary>
internal sealed class UnpaidOrderExpiryService(IServiceScopeFactory scopes, IOptions<EcommerceOptions> options, ILogger<UnpaidOrderExpiryService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); // let the host finish starting (and migrations run) first
            while (!stoppingToken.IsCancellationRequested)
            {
                var hours = options.Value.UnpaidOrderHours;
                if (hours > 0)
                {
                    try
                    {
                        await using var scope = scopes.CreateAsyncScope();
                        var n = await scope.ServiceProvider.GetRequiredService<IUnpaidOrderExpiry>().ExpireAsync(TimeSpan.FromHours(hours), stoppingToken);
                        if (n > 0) logger.LogInformation("Cancelled {Count} unpaid orders.", n);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                    catch (Exception ex) { logger.LogWarning(ex, "Expiring unpaid orders failed; it will be tried again."); }
                }
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { /* shutting down */ }
    }
}
