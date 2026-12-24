namespace PiranhaCommerce.Core.Identity;

/// <summary>
/// Marks a service method that changes something, and names the permission a member of staff needs to call it from the admin.
/// The admin runs every service call through <c>AdminScopeRunner</c>, which refuses the call (with <see cref="Validation.PiranhaCommerceForbiddenException"/>)
/// when the signed-in person lacks it, so a page cannot forget to check. Reading methods carry no attribute: the page's own permission covers them.
/// Put it on the interface method (the admin sees the service through its interface).
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Interface, AllowMultiple = false, Inherited = true)]
public sealed class RequiresPermissionAttribute(string permission) : Attribute
{
    public string Permission { get; } = permission;
}
