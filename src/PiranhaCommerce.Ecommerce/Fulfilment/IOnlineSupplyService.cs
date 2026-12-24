using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

// Where online orders take their stock from: which locations supply them, the rule that shares an order between those locations,
// and the record of what was taken from where.

public interface IOnlineSupplyService
{
    /// <summary>The settings, without asking anything outside (so any page may call it).</summary>
    Task<OnlineSupplyDto> GetAsync(CancellationToken ct = default);

    /// <summary>As <see cref="GetAsync"/>; with the nearest rule chosen it also asks the postcode service whether each supplying location's postcode is known.</summary>
    Task<OnlineSupplyDto> GetCheckedAsync(CancellationToken ct = default);

    [RequiresPermission(Permissions.SettingsManage)]
    Task<OnlineSupplyDto> SaveAsync(OnlineSupplyInput input, CancellationToken ct = default);
}
