namespace PiranhaCommerce.Customers;

public sealed record ResetLinkResultDto(bool Sent, ResetLinkOutcome Outcome);
