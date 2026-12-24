using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Example.Warranty;

internal sealed class WarrantyPermissionContributor : IPermissionContributor
{
    public IEnumerable<Permission> GetPermissions() =>
        [new(WarrantyPermissions.Edit, "Edit warranty terms", "Catalogue", "Set the warranty offered on a product.", [Permissions.CatalogView])];
}
