namespace PiranhaCommerce.Email.Outbox;

public sealed record EmailDispatchResult(int Sent, int Retrying, int GaveUp);
