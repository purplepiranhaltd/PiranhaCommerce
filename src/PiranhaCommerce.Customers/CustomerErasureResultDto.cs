namespace PiranhaCommerce.Customers;

public sealed record CustomerErasureResultDto(Guid CustomerId, DateTimeOffset ErasedUtc, IReadOnlyDictionary<string, int> Changed);
