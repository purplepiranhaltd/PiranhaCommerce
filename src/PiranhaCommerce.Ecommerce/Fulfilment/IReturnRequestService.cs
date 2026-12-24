using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IReturnRequestService
{
    /// <param name="status">null for every status. Newest first.</param>
    Task<PagedResult<ReturnRequestDto>> ListAsync(ReturnRequestStatus? status, int? page, int? pageSize, CancellationToken ct = default);

    Task<ReturnRequestDto?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>How many are waiting for an answer (for a badge).</summary>
    Task<int> WaitingCountAsync(CancellationToken ct = default);

    /// <summary>Newest first. Null when the order does not exist.</summary>
    Task<IReadOnlyList<ReturnRequestDto>?> ListForOrderAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>
    /// Asks to send items back. Only goods that were sent and have not already come back or been asked for can be requested; a cancelled order
    /// cannot. Conflict otherwise. Null when the order does not exist. Who may ask (the order's owner) is the caller's business.
    /// </summary>
    Task<ReturnRequestDto?> RequestAsync(Guid orderId, ReturnRequestInput input, CancellationToken ct = default);

    /// <summary>Says yes, and emails the buyer. Conflict unless it is still Requested. Null when not found.</summary>
    [RequiresPermission(Permissions.OrdersFulfil)]
    Task<ReturnRequestDto?> ApproveAsync(Guid id, ReturnResponseInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>Says no, and emails the buyer. Conflict unless it is still Requested. Null when not found.</summary>
    [RequiresPermission(Permissions.OrdersFulfil)]
    Task<ReturnRequestDto?> RejectAsync(Guid id, ReturnResponseInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>The buyer withdraws a request nobody has answered. False when it is not that order's; conflict once answered.</summary>
    Task<bool> CancelAsync(Guid orderId, Guid id, CancellationToken ct = default);
}
