namespace PiranhaCommerce.Ecommerce;

public sealed record DisputeFileDto(Guid Id, Guid DisputeId, DisputeEvidenceKind Kind, string FileName, string ContentType, long Length, DateTimeOffset UploadedUtc, string? Actor);
