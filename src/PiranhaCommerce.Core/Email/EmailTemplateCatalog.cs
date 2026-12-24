namespace PiranhaCommerce.Core.Email;

internal sealed class EmailTemplateCatalog(IEnumerable<IEmailTemplateContributor> contributors) : IEmailTemplateCatalog
{
    private readonly Lazy<IReadOnlyList<EmailTemplateDescriptor>> _all = new(() =>
    {
        var all = contributors.SelectMany(c => c.GetTemplates()).OrderBy(t => t.Key, StringComparer.Ordinal).ToList();
        var duplicate = all.GroupBy(t => t.Key, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null) throw new InvalidOperationException($"Two packages declare the email template \"{duplicate.Key}\".");
        return all;
    });

    public IReadOnlyList<EmailTemplateDescriptor> All => _all.Value;
    public EmailTemplateDescriptor? Find(string key) => All.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.Ordinal));
}
