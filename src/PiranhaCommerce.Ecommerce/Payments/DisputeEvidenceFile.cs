using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A document the shop attached as evidence for a dispute (a receipt, a proof of delivery, emails with the buyer). The bytes are in the file store.</summary>
[Audited]
public class DisputeEvidenceFile : Entity
{
    public Guid DisputeId { get; set; }
    public DisputeEvidenceKind Kind { get; set; }
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public long Length { get; set; }
    public string? Actor { get; set; }
    public DateTimeOffset UploadedUtc { get; set; }
}
