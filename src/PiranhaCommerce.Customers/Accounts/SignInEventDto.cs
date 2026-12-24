namespace PiranhaCommerce.Customers;

public sealed record SignInEventDto(DateTimeOffset OccurredUtc, string? Actor, string Action, string? Detail);
