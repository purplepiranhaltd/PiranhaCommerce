using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface ITaxClassService
{
    Task<IReadOnlyList<TaxClassDto>> ListClassesAsync(CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxClassDto> CreateClassAsync(TaxClassInput input, CancellationToken ct = default);
    [RequiresPermission(Permissions.SettingsManage)]
    Task<TaxClassDto?> UpdateClassAsync(Guid id, TaxClassInput input, CancellationToken ct = default);
    /// <summary>Conflict when it is the default class or any rule or product still uses it. False when not found.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteClassAsync(Guid id, CancellationToken ct = default);
}
