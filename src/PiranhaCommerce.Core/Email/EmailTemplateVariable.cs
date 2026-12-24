namespace PiranhaCommerce.Core.Email;

/// <summary>One piece of data an email template can show. The <paramref name="Sample"/> is used to preview templates and to check they render.</summary>
public sealed record EmailTemplateVariable(string Name, string Description, object? Sample);
