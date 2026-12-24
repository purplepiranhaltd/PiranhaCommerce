using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Shipping.Manual;

public interface IManualShippingRateService
{
    /// <summary>The method's rate rows. Null when the method does not exist.</summary>
    Task<IReadOnlyList<ManualShippingRateDto>?> GetRatesAsync(Guid shippingMethodId, CancellationToken ct = default);

    /// <summary>
    /// Replaces all the method's rates. Null when the method does not exist; a validation error when rows clash, a zone is unknown, or the
    /// method is priced by another provider.
    /// </summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<IReadOnlyList<ManualShippingRateDto>?> SetRatesAsync(Guid shippingMethodId, ManualShippingRatesInput input, CancellationToken ct = default);
}
