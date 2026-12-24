namespace PiranhaCommerce.Email.Smtp;

/// <summary>An email rendered with the sample values.</summary>
public sealed record EmailTemplatePreviewDto(string Subject, string TextBody, string? HtmlBody);
