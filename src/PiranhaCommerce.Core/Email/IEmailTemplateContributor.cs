namespace PiranhaCommerce.Core.Email;

/// <summary>A package that sends emails declares them here, next to the code that fills in the variables.</summary>
public interface IEmailTemplateContributor
{
    IEnumerable<EmailTemplateDescriptor> GetTemplates();
}
