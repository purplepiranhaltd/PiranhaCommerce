using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Whether a customer may use a code that is limited to a customer group.</summary>
internal static class PromotionEligibility
{
    public static async Task<bool> Async(PiranhaCommerceDbContext db, Promotion? p, Guid? customerId, CancellationToken ct)
    {
        if (p?.CustomerGroupId is not { } groupId) return true;
        return customerId is { } c && await db.Set<PiranhaCommerce.Customers.CustomerGroupMember>().AsNoTracking().AnyAsync(m => m.GroupId == groupId && m.CustomerId == c, ct);
    }
}
