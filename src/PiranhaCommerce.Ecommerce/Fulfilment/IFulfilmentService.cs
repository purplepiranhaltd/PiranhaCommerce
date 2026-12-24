using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IFulfilmentService
{
    /// <summary>Oldest first. Null when the order does not exist.</summary>
    Task<IReadOnlyList<ShipmentDto>?> ListShipmentsAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>
    /// Records a parcel leaving. Only an order being processed can ship. When the last line has gone the order becomes completed, in
    /// the same transaction. Null when the order does not exist; conflict when it cannot be shipped or would send more than was bought.
    /// </summary>
    [RequiresPermission(Permissions.OrdersFulfil)]
    Task<ShipmentDto?> ShipAsync(Guid orderId, ShipmentInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>Which locations the order's stock was taken from. Null when the order does not exist.</summary>
    Task<IReadOnlyList<AllocationDto>?> ListAllocationsAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>What could be moved where, for an order still being sent. Null when the order does not exist.</summary>
    Task<AllocationChoicesDto?> GetAllocationChoicesAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>
    /// Confirms where the order is sent from, or moves unsent items to other supplying locations: the stock goes back on one shelf and
    /// comes off the other, in one transaction. Conflict when a location has not got enough.
    /// </summary>
    [RequiresPermission(Permissions.OrdersFulfil)]
    Task<AllocationChoicesDto?> DecideAllocationAsync(Guid orderId, AllocationDecisionInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>Orders waiting for staff to say where they are sent from.</summary>
    Task<int> AwaitingAllocationCountAsync(CancellationToken ct = default);

    /// <summary>Oldest first. Null when the order does not exist.</summary>
    Task<IReadOnlyList<ReturnDto>?> ListReturnsAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>
    /// Records goods that came back, putting the chosen lines back on the shelf, in one transaction. Only what was shipped (and not
    /// already returned) can come back. Does not move any money: it suggests a refund, which staff then make.
    /// </summary>
    [RequiresPermission(Permissions.OrdersFulfil)]
    Task<ReturnDto?> RecordReturnAsync(Guid orderId, ReturnInput input, string? actor = null, CancellationToken ct = default);
}
