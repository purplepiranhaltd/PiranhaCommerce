namespace PiranhaCommerce.Example.Warranty;

public sealed record WarrantyDto(Guid ProductId, int Months, string? Terms);
