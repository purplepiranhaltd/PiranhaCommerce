namespace PiranhaCommerce.Core.Audit;

/// <summary>
/// Who is making the changes in the current request or admin operation. The API and the admin fill it in from the signed-in user;
/// the audit log reads it when saving. Left empty (background work, a guest at the checkout) the entry shows no person.
/// </summary>
public sealed class AuditActor
{
    public string? Name { get; set; }
}
