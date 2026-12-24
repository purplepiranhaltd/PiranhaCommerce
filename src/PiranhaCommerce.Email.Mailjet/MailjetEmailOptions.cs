namespace PiranhaCommerce.Email.Mailjet;

public sealed class MailjetEmailOptions
{
    public const string SectionName = "PiranhaCommerce:Email:Mailjet";

    /// <summary>The API key (public) of the Mailjet account.</summary>
    public string? ApiKey { get; set; }

    /// <summary>The secret key (private). Keep it out of source control: use a secret or an environment variable.</summary>
    public string? SecretKey { get; set; }

    /// <summary>The sender address. Mailjet only sends from an address or domain you have validated there.</summary>
    public string? FromAddress { get; set; }
    public string? FromName { get; set; }
    public string? ReplyToAddress { get; set; }

    /// <summary>Which Mailjet template each email uses: the email's key (for example <c>order.confirmation</c>) and the template's numeric id in Mailjet. An email with no entry is not sent.</summary>
    public Dictionary<string, long> Templates { get; set; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Subject lines to send in place of the template's own, by email key. Normally leave this empty and keep the subject in the Mailjet template.
    /// A subject is plain text: it cannot use the template language here.
    /// </summary>
    public Dictionary<string, string> Subjects { get; set; } = new(StringComparer.Ordinal);

    /// <summary>Where Mailjet reports a mistake in a template (a bad variable name, say). Optional. The email is not delivered when its template has such a mistake.</summary>
    public string? TemplateErrorReportingAddress { get; set; }

    public string BaseUrl { get; set; } = "https://api.mailjet.com";
    public int TimeoutSeconds { get; set; } = 20;
}
