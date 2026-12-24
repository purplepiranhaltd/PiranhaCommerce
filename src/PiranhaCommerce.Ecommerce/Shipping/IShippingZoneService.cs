using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IShippingZoneService
{
    Task<IReadOnlyList<ShippingZoneDto>> ListAsync(CancellationToken ct = default);
    Task<ShippingZoneDto?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Validation error for a bad region, or a country and postcode start that another zone already holds.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<ShippingZoneDto> CreateAsync(ShippingZoneInput input, CancellationToken ct = default);

    /// <summary>Replaces the name, position and all the regions. Null when not found.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<ShippingZoneDto?> UpdateAsync(Guid id, ShippingZoneInput input, CancellationToken ct = default);

    /// <summary>Conflict while a shipping method's rates use the zone: change those first, so the methods offered do not change by surprise. False when not found.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
