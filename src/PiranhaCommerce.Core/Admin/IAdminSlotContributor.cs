namespace PiranhaCommerce.Core.Admin;

/// <summary>Plugins implement this to contribute components to admin slots.</summary>
public interface IAdminSlotContributor
{
    IEnumerable<AdminSlotItem> GetItems();
}
