using PiranhaCommerce.Core.Email;

namespace PiranhaCommerce.Email.Mailjet;

/// <summary>One email the installed packages can send, with the data its Mailjet template can use and which Mailjet template it is set to.</summary>
public sealed record MailjetTemplateDto(string Key, string Name, string Description, long? MailjetTemplateId, IReadOnlyList<EmailTemplateVariable> Variables);
