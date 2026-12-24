using Microsoft.AspNetCore.Authorization;

namespace PiranhaCommerce.Core.Identity;

public sealed class PermissionRequirement(string key) : IAuthorizationRequirement
{
    public string Key { get; } = key;
}
