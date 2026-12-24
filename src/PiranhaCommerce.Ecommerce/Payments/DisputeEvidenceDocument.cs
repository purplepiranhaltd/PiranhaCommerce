namespace PiranhaCommerce.Ecommerce;

/// <summary>A document attached to the evidence (PDF, JPEG or PNG, one per kind). Open it when you send it; the caller of <see cref="OpenAsync"/> disposes the stream.</summary>
public sealed record DisputeEvidenceDocument(DisputeEvidenceKind Kind, string FileName, string ContentType, long Length, Func<CancellationToken, Task<Stream>> OpenAsync);
