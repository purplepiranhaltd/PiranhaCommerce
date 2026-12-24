using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using PiranhaCommerce.Core.Email;

namespace PiranhaCommerce.Email.Smtp;

/// <summary>
/// Sends every platform email through an SMTP server. The words come from this package's own templates (edited in its admin section,
/// or the shipped defaults) filled in with the message's variables. Scoped, because the templates are read from the database.
/// </summary>
public sealed class SmtpEmailSender(IOptions<SmtpEmailOptions> options, ISmtpTemplateStore templates, ILogger<SmtpEmailSender> logger) : IEmailSender, IConfigurableEmailSender
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Options.Host);

    private SmtpEmailOptions Options => options.Value;

    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var o = Options;
        if (string.IsNullOrWhiteSpace(o.Host)) throw new EmailNotDeliverableException("SMTP is not configured: PiranhaCommerce:Email:Smtp:Host is empty.");
        if (!TryAddress(o.FromAddress, out var from)) throw new EmailNotDeliverableException("SMTP is not configured: PiranhaCommerce:Email:Smtp:FromAddress is not a valid address.");
        if (!string.IsNullOrWhiteSpace(o.FromName)) from.Name = Clean(o.FromName);

        // One recipient, parsed as an address: a value like "a@x.com, b@y.com" or one carrying header text is refused rather than sent.
        if (!TryAddress(message.To, out var to) || (message.To ?? "").Contains(',') || (message.To ?? "").Contains(';'))
            throw new EmailNotDeliverableException("The recipient is not a single valid email address.");

        // An address that can never deliver (an erased customer's placeholder) is not worth a connection: skip it before touching the server.
        if (UndeliverableAddress.IsUndeliverable(message.To))
        {
            logger.LogInformation("Email not sent: the recipient address can never deliver.");
            return;
        }

        var mime = new MimeMessage();
        mime.From.Add(from);
        mime.To.Add(to);
        if (!string.IsNullOrWhiteSpace(o.ReplyToAddress))
        {
            if (!TryAddress(o.ReplyToAddress, out var reply)) throw new EmailNotDeliverableException("SMTP is not configured: PiranhaCommerce:Email:Smtp:ReplyToAddress is not a valid address.");
            mime.ReplyTo.Add(reply);
        }
        var content = await RenderAsync(message, ct);
        mime.Subject = Clean(content.Subject);
        mime.Body = new BodyBuilder { TextBody = content.Text, HtmlBody = content.Html }.ToMessageBody();

        using var client = new SmtpClient { Timeout = Math.Max(1, o.TimeoutSeconds) * 1000 };
        var secure = o.Security switch
        {
            SmtpSecurity.StartTls => SecureSocketOptions.StartTls,
            SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
            SmtpSecurity.None => SecureSocketOptions.None,
            _ => SecureSocketOptions.StartTlsWhenAvailable,
        };

        await client.ConnectAsync(o.Host, o.Port, secure, ct);
        if (!string.IsNullOrWhiteSpace(o.Username)) await client.AuthenticateAsync(o.Username, o.Password ?? "", ct);
        await client.SendAsync(new MailKit.SendRequest(mime), ct);
        await client.DisconnectAsync(quit: true, ct);

        // The recipient and subject are not logged: they identify a customer and a reset subject says what the mail is for.
        logger.LogInformation("Email sent through {Host}:{Port}.", o.Host, o.Port);
    }

    private async Task<(string Subject, string Text, string? Html)> RenderAsync(EmailMessage message, CancellationToken ct)
    {
        var stored = await templates.FindAsync(message.TemplateKey, ct);
        var subject = stored?.Subject; var text = stored?.TextBody; var html = stored?.HtmlBody;
        if (stored is null)
        {
            var fallback = SmtpTemplateDefaults.Find(message.TemplateKey)
                ?? throw new EmailNotDeliverableException($"There is no SMTP template for \"{message.TemplateKey}\". Write one in the admin under Email > Templates.");
            (subject, text, html) = (fallback.Subject, fallback.TextBody, fallback.HtmlBody);
        }

        var variables = message.Variables ?? new Dictionary<string, object?>();
        return (SmtpTemplateRenderer.OneLine(await SmtpTemplateRenderer.RenderAsync(subject!, variables, html: false)),
            await SmtpTemplateRenderer.RenderAsync(text!, variables, html: false),
            html is null ? null : await SmtpTemplateRenderer.RenderAsync(html, variables, html: true));
    }

    /// <summary>A real address has a name and a domain; "ada" alone parses but would be a local mailbox, so it is refused.</summary>
    private static bool TryAddress(string? text, out MailboxAddress address)
    {
        address = null!;
        if (string.IsNullOrWhiteSpace(text) || !MailboxAddress.TryParse(text, out var parsed)) return false;
        var at = parsed.Address.LastIndexOf('@');
        if (at <= 0 || at == parsed.Address.Length - 1) return false;
        address = parsed;
        return true;
    }

    /// <summary>A header value is one line: carriage returns and line feeds could start a new header.</summary>
    private static string Clean(string value) => value.Replace('\r', ' ').Replace('\n', ' ').Trim();
}
