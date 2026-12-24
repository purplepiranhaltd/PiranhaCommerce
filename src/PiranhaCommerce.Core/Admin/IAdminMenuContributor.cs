namespace PiranhaCommerce.Core.Admin;

/// <summary>Plugins implement this to add menu entries to the admin area.</summary>
public interface IAdminMenuContributor
{
    IEnumerable<AdminMenuItem> GetMenuItems();
}
