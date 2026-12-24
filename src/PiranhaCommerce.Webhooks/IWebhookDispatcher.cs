using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Webhooks;

public interface IWebhookDispatcher
{
    /// <summary>
    /// One pass of the sender: turns new events into deliveries (one per interested endpoint that already existed when the event happened), sends the
    /// deliveries that are due, and puts failed ones back for a later try or gives up on them. Safe to run at any time and from several hosts at once.
    /// </summary>
    Task<DispatchResult> DispatchDueAsync(CancellationToken ct = default);

    /// <summary>Sends a <c>webhook.test</c> event to one endpoint now, whether or not it is switched on, and returns what happened. Null when the endpoint does not exist.</summary>
    [RequiresPermission(Permissions.WebhooksManage)]
    Task<WebhookDeliveryDto?> SendTestAsync(Guid endpointId, CancellationToken ct = default);

    /// <summary>Deletes events and finished deliveries older than the retention period. Returns how many events went.</summary>
    Task<int> PurgeAsync(CancellationToken ct = default);
}
