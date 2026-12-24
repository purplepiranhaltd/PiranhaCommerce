using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Email.Outbox;

/// <summary>
/// One email waiting to be sent, or the record of one that was. <see cref="VariablesJson"/> can hold a password-reset link, so it is emptied the moment the
/// email is sent. A failed email keeps it for a few days so it can be sent again.
/// </summary>
public class EmailOutboxItem : Entity
{
    public required string To { get; set; }
    public required string TemplateKey { get; set; }
    public string VariablesJson { get; set; } = "{}";
    public EmailOutboxStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptUtc { get; set; }

    /// <summary>While a sender is working on it, so another host does not send it too.</summary>
    public DateTimeOffset? LockedUntilUtc { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? CompletedUtc { get; set; }
}
