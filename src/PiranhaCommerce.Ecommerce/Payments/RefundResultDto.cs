namespace PiranhaCommerce.Ecommerce;

/// <param name="Outcome">Recorded, AlreadyRecorded, Unreconciled (money moved but could not be booked: see the unreconciled list) or Pending (the gateway is still processing it).</param>
public sealed record RefundResultDto(string Provider, string Reference, string Status, decimal Amount, string Currency, string Outcome);
