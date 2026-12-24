using PiranhaCommerce.Core.Email;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>The templates a test host's catalog would have, without a host.</summary>
internal sealed class TestCatalog(params EmailTemplateDescriptor[] templates) : IEmailTemplateCatalog
{
    public IReadOnlyList<EmailTemplateDescriptor> All { get; } = templates;
    public EmailTemplateDescriptor? Find(string key) => All.FirstOrDefault(t => t.Key == key);
}
