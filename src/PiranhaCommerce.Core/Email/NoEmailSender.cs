using Microsoft.Extensions.Logging;

namespace PiranhaCommerce.Core.Email;

/// <summary>Registered when no real sender is: it records that an email was skipped, without its data (which may hold a reset link).</summary>
internal sealed class NoEmailSender(ILogger<NoEmailSender> logger) : IEmailSender, IConfigurableEmailSender
{
    public bool IsConfigured => false;

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        logger.LogWarning("Email not sent (no IEmailSender is registered): template \"{TemplateKey}\". Register an email plugin to send mail.", message.TemplateKey);
        return Task.CompletedTask;
    }
}
