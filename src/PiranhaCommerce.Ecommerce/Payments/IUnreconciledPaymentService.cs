using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IUnreconciledPaymentService
{
    /// <param name="resolved">null for both, false for what still needs attention, true for what has been dealt with. Newest first.</param>
    Task<PagedResult<UnreconciledPaymentDto>> ListAsync(int? page, int? pageSize, bool? resolved, CancellationToken ct = default);

    /// <summary>How many are still open (for a badge or a health check).</summary>
    Task<int> OpenCountAsync(CancellationToken ct = default);

    Task<UnreconciledPaymentDto?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Marks it dealt with, with a note of what was done (the money is not moved: that happened at the gateway or by hand). Conflict when
    /// it is already resolved. Null when not found.
    /// </summary>
    [RequiresPermission(Permissions.OrdersRefundEverywhere)]
    Task<UnreconciledPaymentDto?> ResolveAsync(Guid id, ResolveUnreconciledInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>
    /// Tries to book it again (for example after the order was corrected). On success it is resolved with the new payment. Conflict, with
    /// the reason, when it still cannot be booked. Null when not found.
    /// </summary>
    [RequiresPermission(Permissions.OrdersRefundEverywhere)]
    Task<UnreconciledPaymentDto?> RetryAsync(Guid id, string? actor = null, CancellationToken ct = default);
}
