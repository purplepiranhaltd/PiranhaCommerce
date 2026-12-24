namespace PiranhaCommerce.Core.Email;

/// <summary>
/// What one email is and what data it carries. The names in <see cref="Variables"/> are a public contract: templates (in an SMTP
/// admin, or in a provider such as Mailjet) refer to them, so changing one breaks those templates.
/// </summary>
public sealed record EmailTemplateDescriptor(string Key, string Name, string Description, IReadOnlyList<EmailTemplateVariable> Variables)
{
    /// <summary>The sample value of every variable, for previews.</summary>
    public IReadOnlyDictionary<string, object?> Samples => Variables.ToDictionary(v => v.Name, v => v.Sample);
}
