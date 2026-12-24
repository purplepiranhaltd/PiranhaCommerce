namespace PiranhaCommerce.Core.Email;

/// <summary>Every email the installed packages can send. A sender uses this to list, preview and map templates.</summary>
public interface IEmailTemplateCatalog
{
    IReadOnlyList<EmailTemplateDescriptor> All { get; }
    EmailTemplateDescriptor? Find(string key);
}
