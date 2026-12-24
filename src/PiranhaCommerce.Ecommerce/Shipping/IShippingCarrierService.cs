using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IShippingCarrierService
{
    Task<IReadOnlyList<ShippingCarrierDto>> ListAsync(bool activeOnly, CancellationToken ct = default);
    Task<ShippingCarrierDto?> GetAsync(Guid id, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<ShippingCarrierDto> CreateAsync(ShippingCarrierInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<ShippingCarrierDto?> UpdateAsync(Guid id, ShippingCarrierInput input, CancellationToken ct = default);

    /// <summary>Parcels already sent keep the carrier name and link they were given, so deleting is always safe.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
