using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IDisputeService
{
    /// <summary>
    /// Sends evidence for an open dispute through its provider. Validation error when the provider cannot take evidence from here, nothing is
    /// filled in, or the dispute has already been answered; conflict when it is no longer open. Null when the dispute does not exist.
    /// </summary>
    [RequiresPermission(Permissions.OrdersRefundEverywhere)]
    Task<PaymentDisputeDto?> SubmitEvidenceAsync(Guid disputeId, DisputeEvidenceInput input, CancellationToken ct = default);

    /// <param name="status">null for all. Newest first.</param>
    Task<PagedResult<PaymentDisputeDto>> ListAsync(DisputeStatus? status, int? page, int? pageSize, CancellationToken ct = default);

    /// <summary>Newest first. Null when the order does not exist.</summary>
    Task<IReadOnlyList<PaymentDisputeDto>?> ListForOrderAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>The documents attached to a dispute. Null when the dispute does not exist.</summary>
    Task<IReadOnlyList<DisputeFileDto>?> ListFilesAsync(Guid disputeId, CancellationToken ct = default);

    /// <summary>
    /// Attaches a PDF, JPEG or PNG document (one per kind) to an open dispute whose evidence has not been sent. It goes to the provider with the next save or send.
    /// Validation error for a wrong type, an empty or too big file; conflict when the dispute is decided, the evidence has been sent, or there is one of that kind already. Null when the dispute does not exist.
    /// </summary>
    [RequiresPermission(Permissions.OrdersRefundEverywhere)]
    Task<DisputeFileDto?> AddFileAsync(Guid disputeId, DisputeEvidenceKind kind, Stream content, string fileName, string? actor, CancellationToken ct = default);

    Task<DisputeFileDownload?> OpenFileAsync(Guid disputeId, Guid fileId, CancellationToken ct = default);

    /// <summary>Removes a document; conflict once the evidence has been sent.</summary>
    [RequiresPermission(Permissions.OrdersRefundEverywhere)]
    Task<bool> DeleteFileAsync(Guid disputeId, Guid fileId, CancellationToken ct = default);

    /// <summary>How many are still open (for a badge).</summary>
    Task<int> OpenCountAsync(CancellationToken ct = default);
}
