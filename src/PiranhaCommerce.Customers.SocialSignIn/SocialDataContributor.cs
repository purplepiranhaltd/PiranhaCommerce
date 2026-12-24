using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>Linked social accounts in a customer's export, and gone when they are erased.</summary>
internal sealed class SocialDataContributor(PiranhaCommerceDbContext db) : ICustomerDataContributor
{
    public string Name => "social-sign-in";

    public Task<IReadOnlyList<string>> CheckErasureAsync(CustomerSubject subject, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>([]);

    public async Task<object?> ExportAsync(CustomerSubject subject, CancellationToken ct = default)
    {
        var rows = await db.Set<CustomerExternalLogin>().AsNoTracking().Where(l => l.CustomerId == subject.CustomerId)
            .Select(l => new LinkedIdentityDto(l.Provider, l.Email, l.LinkedUtc, l.LastUsedUtc)).ToListAsync(ct);
        return rows.Count == 0 ? null : rows;
    }

    public async Task<int> EraseAsync(CustomerSubject subject, CancellationToken ct = default)
        => await db.Set<CustomerExternalLogin>().Where(l => l.CustomerId == subject.CustomerId).ExecuteDeleteAsync(ct);
}
