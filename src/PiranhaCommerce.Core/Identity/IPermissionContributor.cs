namespace PiranhaCommerce.Core.Identity;

/// <summary>
/// A package implements this to add its own permissions. Register with <c>services.AddSingleton&lt;IPermissionContributor, T&gt;()</c>;
/// then guard its API endpoints with <c>RequirePermission(key)</c> and its admin pages with <c>[Authorize(Policy = PermissionPolicies.For(key))]</c>.
/// </summary>
public interface IPermissionContributor
{
    IEnumerable<Permission> GetPermissions();
}
