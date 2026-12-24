using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IOrderService
{
    /// <summary>Newest first. <paramref name="search"/> matches an order number (with or without the ORD- prefix) or part of the email.</summary>
    Task<PagedResult<OrderSummaryDto>> ListAsync(int? page, int? pageSize, OrderStage? stage, string? search, CancellationToken ct = default, bool awaitingAllocation = false);

    Task<OrderDto?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>One customer's own orders, newest first.</summary>
    Task<PagedResult<OrderSummaryDto>> ListForCustomerAsync(Guid customerId, int? page, int? pageSize, CancellationToken ct = default);

    /// <summary>Null when the order does not exist OR belongs to someone else (the two look the same on purpose).</summary>
    Task<OrderDto?> GetForCustomerAsync(Guid customerId, Guid id, CancellationToken ct = default);

    Task<OrderDto?> GetByNumberAsync(long number, CancellationToken ct = default);

    /// <summary>
    /// Turns a basket into an order, all or nothing: the order, its numbered copy of every price/name/address, and the stock taken
    /// from the shelf are committed in ONE transaction, so there is never an order without its stock movements or the reverse.
    /// Checking out the same basket again returns the same order. Null when the basket does not exist. Conflict when stock is
    /// short, or the basket is empty or holds something no longer published.
    /// </summary>
    [RequiresPermission(Permissions.OrdersCreate)]
    Task<OrderDto?> CheckoutAsync(Guid basketId, CheckoutInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>
    /// Moves an order to a later stage (see <see cref="OrderStages.Next"/>). Cancelling puts the stock back, once, in the same
    /// transaction. Null when the order does not exist; conflict when the move is not allowed from the current stage.
    /// </summary>
    [RequiresPermission(Permissions.OrdersFulfil)]
    Task<OrderDto?> ChangeStageAsync(Guid id, OrderStage to, string? actor = null, CancellationToken ct = default);
}
