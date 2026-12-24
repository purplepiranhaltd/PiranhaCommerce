namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>What staff can do about a customer's linked social accounts.</summary>
public interface ISocialSignInAdminService
{
    Task<IReadOnlyList<LinkedIdentityDto>> ListAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>Unlinks it, so that social account can no longer sign in. Recorded in their sign-in history. False when it was not linked.</summary>
    [PiranhaCommerce.Core.Identity.RequiresPermission(PiranhaCommerce.Core.Identity.Permissions.CustomersManage)]
    Task<bool> UnlinkAsync(Guid customerId, string provider, string? actor = null, CancellationToken ct = default);
}
