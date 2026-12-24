namespace PiranhaCommerce.Email.Smtp;

public sealed record EmailTemplateSummaryDto(string Key, string Name, string Description, EmailTemplateStatus Status, DateTimeOffset? UpdatedUtc);
