namespace PiranhaCommerce.Ecommerce;

/// <param name="Reference">The gateway's unique id for this payment, refund or dispute. Replays of the same webhook carry the same one, which is what makes them harmless.</param>
/// <param name="Detail">For a dispute, the reason the bank gave. Optional.</param>
/// <param name="RespondBy">For a dispute that has just opened, when the shop must answer by. Optional.</param>
/// <param name="Fee">For a dispute, the fee the provider has charged the shop for it so far (in the dispute's currency), when it says. Optional.</param>
public sealed record GatewayEvent(GatewayEventKind Kind, Guid OrderId, decimal Amount, string Currency, string Reference, string? Detail = null, DateTimeOffset? RespondBy = null, decimal? Fee = null);
