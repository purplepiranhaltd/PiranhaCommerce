namespace PiranhaCommerce.Core.Identity;

/// <summary>Managing API keys, from the admin.</summary>
public interface IApiKeyService
{
    Task<IReadOnlyList<ApiKeyDto>> ListAsync(CancellationToken ct = default);

    [RequiresPermission(Permissions.StaffManageEverywhere)]
    Task<ApiKeyCreated> CreateAsync(ApiKeyInput input, CancellationToken ct = default);

    /// <summary>Changes which roles the key acts with. Null when there is no such key.</summary>
    [RequiresPermission(Permissions.StaffManageEverywhere)]
    Task<ApiKeyDto?> SetRolesAsync(Guid id, IReadOnlyList<string> roles, CancellationToken ct = default);

    /// <summary>Stops the key working at once. It cannot be switched back on: make a new one. False when there is no such key.</summary>
    [RequiresPermission(Permissions.StaffManageEverywhere)]
    Task<bool> RevokeAsync(Guid id, CancellationToken ct = default);
}
