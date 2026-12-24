namespace PiranhaCommerce.Ecommerce;

/// <summary>What a document is evidence of. One document per kind per dispute (the bank has one place for each).</summary>
public enum DisputeEvidenceKind
{
    Receipt = 0,
    ShippingDocumentation = 1,
    CustomerCommunication = 2,
    ServiceDocumentation = 3,
    CancellationPolicy = 4,
    RefundPolicy = 5,
    CustomerSignature = 6,
    Other = 7,
}
