using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Tax.Manual;

public interface ITaxRateService
{
    Task<IReadOnlyList<TaxRuleDto>> ListAsync(CancellationToken ct = default);
    /// <summary>Validation error when the class already has a rule for that country.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxRuleDto> CreateAsync(TaxRuleInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxRuleDto?> UpdateAsync(Guid id, TaxRuleInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
