namespace PiranhaCommerce.Core.Email;

/// <summary>
/// One email to send: who it is for, WHICH email it is (<paramref name="TemplateKey"/>), and the data it needs. It deliberately has no
/// subject or body: the words belong to the email sender. An SMTP sender keeps its own editable templates (and so has an admin section
/// for them); a provider such as Mailjet maps the key to a template in its own system (and its admin is where it is edited).
/// </summary>
/// <param name="TemplateKey">Names the kind of message, e.g. <c>order.confirmation</c>. Declared by the package that sends it, with <see cref="IEmailTemplateContributor"/>.</param>
/// <param name="Variables">
/// The data, named exactly as the template's descriptor lists. Plain values only (strings, numbers, booleans, null, and lists or
/// dictionaries of those). Money is already formatted. May hold secrets such as a reset link, so a sender must not log it.
/// </param>
public sealed record EmailMessage(string To, string TemplateKey, IReadOnlyDictionary<string, object?> Variables);
