using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IShippingService
{
    Task<IReadOnlyList<ShippingMethodDto>> ListAsync(bool activeOnly, CancellationToken ct = default);

    /// <summary>The installed providers a method can use.</summary>
    IReadOnlyList<ShippingProviderDto> ListProviders();

    /// <summary>Validation error when the provider is not installed.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<ShippingMethodDto> CreateAsync(ShippingMethodInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<ShippingMethodDto?> UpdateAsync(Guid id, ShippingMethodInput input, CancellationToken ct = default);
    /// <summary>Orders keep their own copy of the method name and price, so deleting is always safe. The provider's own settings for it go too.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
