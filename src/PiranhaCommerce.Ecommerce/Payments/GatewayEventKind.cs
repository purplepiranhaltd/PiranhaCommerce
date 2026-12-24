namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// PaymentConfirmed and RefundConfirmed are money that moved. The rest are about trouble after the fact: a buyer disputed a payment with their
/// bank (opened, then won or lost: a lost one is money taken back, booked as a refund), or a refund the shop started could not be completed.
/// </summary>
public enum GatewayEventKind { PaymentConfirmed = 0, RefundConfirmed = 1, DisputeOpened = 2, DisputeWon = 3, DisputeLost = 4, RefundFailed = 5 }
