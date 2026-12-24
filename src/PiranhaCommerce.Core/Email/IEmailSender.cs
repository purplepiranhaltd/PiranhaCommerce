namespace PiranhaCommerce.Core.Email;

/// <summary>
/// The one way the platform sends email (password resets, order confirmations, ...). Nothing here knows about SMTP or any
/// provider: a plugin registers its own implementation (SMTP, Mailjet, ...) and replaces the default, which only logs that nothing
/// was sent.
/// </summary>
public interface IEmailSender
{
    /// <summary>Throws if the provider refuses the message or has no template for its key. Callers decide whether a failure matters (an order never fails because an email did).</summary>
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}
