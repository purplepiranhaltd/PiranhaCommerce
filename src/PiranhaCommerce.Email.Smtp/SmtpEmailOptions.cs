namespace PiranhaCommerce.Email.Smtp;

/// <summary>
/// SMTP settings (section <c>PiranhaCommerce:Email:Smtp</c>). Keep the password out of source control: user secrets in development,
/// your host's secret store in production. Server certificates are always validated.
/// </summary>
public sealed class SmtpEmailOptions
{
    public const string SectionName = "PiranhaCommerce:Email:Smtp";

    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;

    /// <summary>Leave empty for a server that needs no sign-in.</summary>
    public string? Username { get; set; }
    public string? Password { get; set; }

    /// <summary>The sender address shown to shoppers. Most servers only accept an address they have verified.</summary>
    public string? FromAddress { get; set; }
    public string? FromName { get; set; }

    /// <summary>Where replies go, if not to the sender address.</summary>
    public string? ReplyToAddress { get; set; }

    public int TimeoutSeconds { get; set; } = 20;
}
