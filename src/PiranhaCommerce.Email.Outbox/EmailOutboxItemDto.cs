namespace PiranhaCommerce.Email.Outbox;

/// <summary>One stored email as staff see it. Never includes the data, which can hold a reset link.</summary>
public sealed record EmailOutboxItemDto(Guid Id, string To, string TemplateKey, string Status, int Attempts, string? LastError, DateTimeOffset CreatedUtc, DateTimeOffset? CompletedUtc, DateTimeOffset NextAttemptUtc, bool CanSendAgain);
