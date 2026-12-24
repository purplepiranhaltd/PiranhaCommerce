using Microsoft.AspNetCore.Authorization;

namespace PiranhaCommerce.Core.Identity;

internal sealed class PermissionHandler(StaffPermissionService permissions) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (await permissions.HasAsync(context.User, requirement.Key)) context.Succeed(requirement);
    }
}
