namespace PiranhaCommerce.Email.Outbox;

public sealed class EmailOutboxOptions
{
    public const string SectionName = "PiranhaCommerce:Email:Outbox";

    /// <summary>How often the background sender looks for mail that is due, in seconds. 0 turns it off (mail is still stored, and sent when it is on again).</summary>
    public int PollSeconds { get; set; } = 10;

    /// <summary>Tries before an email is given up on and marked failed.</summary>
    public int MaxAttempts { get; set; } = 5;

    /// <summary>Sent and failed emails are deleted after this many days. Short on purpose: they name customers.</summary>
    public int RetentionDays { get; set; } = 14;

    /// <summary>A failed email keeps its data, so it can be sent again, for this many days. Then the data is emptied (the row stays until <see cref="RetentionDays"/>).</summary>
    public int FailedDataDays { get; set; } = 3;
}
