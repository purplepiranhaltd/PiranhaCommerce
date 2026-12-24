using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace PiranhaCommerce.Email.Outbox;

/// <summary>Runs <see cref="IEmailOutboxDispatcher.DispatchDueAsync"/> every few seconds. Off when <see cref="EmailOutboxOptions.PollSeconds"/> is 0.</summary>
internal sealed class EmailOutboxService(IServiceScopeFactory scopes, IOptions<EmailOutboxOptions> options, ILogger<EmailOutboxService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken); // let the host finish starting (and migrations run) first
            var lastPurge = DateTimeOffset.MinValue;
            while (!stoppingToken.IsCancellationRequested)
            {
                var seconds = options.Value.PollSeconds;
                if (seconds > 0)
                {
                    try
                    {
                        await using var scope = scopes.CreateAsyncScope();
                        var dispatcher = scope.ServiceProvider.GetRequiredService<IEmailOutboxDispatcher>();
                        await dispatcher.DispatchDueAsync(stoppingToken);
                        if (DateTimeOffset.UtcNow - lastPurge > TimeSpan.FromHours(6)) { await dispatcher.PurgeAsync(stoppingToken); lastPurge = DateTimeOffset.UtcNow; }
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                    catch (Exception ex) { logger.LogWarning(ex, "Sending queued email failed; it will be tried again."); }
                }
                await Task.Delay(TimeSpan.FromSeconds(Math.Max(1, seconds)), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { /* shutting down */ }
    }
}
