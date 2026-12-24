using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Email.Smtp;

internal sealed class EmailTemplateService(ISmtpTemplateStore store, IEmailTemplateCatalog catalog) : IEmailTemplateService
{
    public async Task<IReadOnlyList<EmailTemplateSummaryDto>> ListAsync(CancellationToken ct = default)
    {
        var stored = (await store.ListAsync(ct)).ToDictionary(s => s.Key);
        return catalog.All.Select(d =>
        {
            stored.TryGetValue(d.Key, out var s);
            return new EmailTemplateSummaryDto(d.Key, d.Name, d.Description, StatusOf(d.Key, s), s?.UpdatedUtc);
        }).ToList();
    }

    public async Task<EmailTemplateDto?> GetAsync(string key, CancellationToken ct = default)
    {
        var descriptor = catalog.Find(key);
        if (descriptor is null) return null;
        return Build(descriptor, await store.FindAsync(key, ct));
    }

    public async Task<EmailTemplateDto?> SaveAsync(string key, EmailTemplateInput input, string? actor = null, CancellationToken ct = default)
    {
        var descriptor = catalog.Find(key);
        if (descriptor is null) return null;
        ModelValidator.ValidateOrThrow(input);
        var html = string.IsNullOrWhiteSpace(input.HtmlBody) ? null : input.HtmlBody;
        await CheckAsync(descriptor, input.Subject, input.TextBody, html);

        await store.SaveAsync(new StoredSmtpTemplate(key, input.Subject, input.TextBody, html, DateTimeOffset.UtcNow, actor), ct);
        return Build(descriptor, await store.FindAsync(key, ct));
    }

    public async Task<EmailTemplateDto?> ResetAsync(string key, CancellationToken ct = default)
    {
        var descriptor = catalog.Find(key);
        if (descriptor is null) return null;
        await store.DeleteAsync(key, ct);
        return Build(descriptor, null);
    }

    public async Task<EmailTemplatePreviewDto?> PreviewAsync(string key, EmailTemplateInput? input, CancellationToken ct = default)
    {
        var descriptor = catalog.Find(key);
        if (descriptor is null) return null;

        string subject, text; string? html;
        if (input is not null)
        {
            subject = input.Subject; text = input.TextBody; html = string.IsNullOrWhiteSpace(input.HtmlBody) ? null : input.HtmlBody;
        }
        else
        {
            var current = Build(descriptor, await store.FindAsync(key, ct));
            subject = current.Subject; text = current.TextBody; html = current.HtmlBody;
        }
        return await CheckAsync(descriptor, subject, text, html);
    }

    /// <summary>Parses and renders all three parts with the sample data; the first problem is a validation error naming the part.</summary>
    private static async Task<EmailTemplatePreviewDto> CheckAsync(EmailTemplateDescriptor d, string subject, string text, string? html)
    {
        var samples = d.Samples;
        async Task<string> Part(string field, string source, bool isHtml)
        {
            if (SmtpTemplateRenderer.Check(source) is { } parseError)
                throw new PiranhaCommerceValidationException(field, $"This template is not valid: {parseError}");
            try { return await SmtpTemplateRenderer.RenderAsync(source, samples, isHtml); }
            catch (Exception ex) when (ex is not PiranhaCommerceValidationException)
            {
                throw new PiranhaCommerceValidationException(field, $"This template could not be rendered: {ex.Message}");
            }
        }

        var renderedSubject = SmtpTemplateRenderer.OneLine(await Part(nameof(EmailTemplateInput.Subject), subject, false));
        var renderedText = await Part(nameof(EmailTemplateInput.TextBody), text, false);
        var renderedHtml = html is null ? null : await Part(nameof(EmailTemplateInput.HtmlBody), html, true);
        return new EmailTemplatePreviewDto(renderedSubject, renderedText, renderedHtml);
    }

    private static EmailTemplateStatus StatusOf(string key, StoredSmtpTemplate? stored) =>
        stored is not null ? EmailTemplateStatus.Customised : SmtpTemplateDefaults.Find(key) is not null ? EmailTemplateStatus.Default : EmailTemplateStatus.NotSetUp;

    private static EmailTemplateDto Build(EmailTemplateDescriptor d, StoredSmtpTemplate? stored)
    {
        var fallback = SmtpTemplateDefaults.Find(d.Key);
        var subject = stored?.Subject ?? fallback?.Subject ?? "";
        var text = stored?.TextBody ?? fallback?.TextBody ?? "";
        var html = stored is not null ? stored.HtmlBody : fallback?.HtmlBody;
        return new EmailTemplateDto(d.Key, d.Name, d.Description, StatusOf(d.Key, stored),
            d.Variables.Select(v => new EmailTemplateVariableDto(v.Name, v.Description)).ToList(), subject, text, html, stored?.UpdatedUtc, stored?.UpdatedBy);
    }
}
