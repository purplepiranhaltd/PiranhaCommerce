namespace PiranhaCommerce.Webhooks;

/// <param name="FannedOut">Events turned into deliveries.</param>
/// <param name="Delivered">Deliveries that succeeded.</param>
/// <param name="Retrying">Deliveries that failed and will be tried again.</param>
/// <param name="GaveUp">Deliveries that failed for the last time.</param>
public sealed record DispatchResult(int FannedOut, int Delivered, int Retrying, int GaveUp);
