namespace PiranhaCommerce.Email.Smtp;

public sealed record StoredSmtpTemplate(string Key, string Subject, string TextBody, string? HtmlBody, DateTimeOffset UpdatedUtc, string? UpdatedBy);
