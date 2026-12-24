using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Customers.SocialSignIn;

internal sealed class SocialSignInAdminService(PiranhaCommerceDbContext db, ICustomerExternalAccess access) : ISocialSignInAdminService
{
    public async Task<IReadOnlyList<LinkedIdentityDto>> ListAsync(Guid customerId, CancellationToken ct = default)
        => await db.Set<CustomerExternalLogin>().AsNoTracking().Where(l => l.CustomerId == customerId).OrderBy(l => l.Provider)
            .Select(l => new LinkedIdentityDto(l.Provider, l.Email, l.LinkedUtc, l.LastUsedUtc)).ToListAsync(ct);

    public async Task<bool> UnlinkAsync(Guid customerId, string provider, string? actor = null, CancellationToken ct = default)
    {
        var name = provider.ToLowerInvariant();
        if (await db.Set<CustomerExternalLogin>().Where(l => l.CustomerId == customerId && l.Provider == name).ExecuteDeleteAsync(ct) == 0) return false;
        await access.RecordByStaffAsync(customerId, "social-unlinked", actor, name, ct);
        return true;
    }
}
