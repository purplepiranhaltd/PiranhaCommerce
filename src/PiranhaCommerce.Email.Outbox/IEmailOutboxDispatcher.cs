namespace PiranhaCommerce.Email.Outbox;

public interface IEmailOutboxDispatcher
{
    /// <summary>One pass: sends the emails that are due and puts failed ones back for later or gives up on them. Safe to run at any time and from several hosts at once.</summary>
    Task<EmailDispatchResult> DispatchDueAsync(CancellationToken ct = default);

    /// <summary>Deletes finished emails older than the retention period. Returns how many.</summary>
    Task<int> PurgeAsync(CancellationToken ct = default);
}
