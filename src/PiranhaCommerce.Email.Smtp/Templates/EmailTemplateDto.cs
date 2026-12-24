namespace PiranhaCommerce.Email.Smtp;

public sealed record EmailTemplateDto(
    string Key, string Name, string Description, EmailTemplateStatus Status, IReadOnlyList<EmailTemplateVariableDto> Variables,
    string Subject, string TextBody, string? HtmlBody, DateTimeOffset? UpdatedUtc, string? UpdatedBy);
