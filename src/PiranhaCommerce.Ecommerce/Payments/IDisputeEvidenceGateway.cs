namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A gateway that can send the shop's evidence for a dispute to the bank. Optional, like refunding: without it the shop answers in the
/// provider's own dashboard. Implement it on the same class as <see cref="IPaymentGateway"/>.
/// </summary>
public interface IDisputeEvidenceGateway : IPaymentGateway
{
    /// <summary>
    /// Sends the evidence for the dispute with the gateway's own id. With <see cref="DisputeEvidence.Submit"/> false it is only saved at the
    /// gateway and can still be changed; true sends it to the bank, after which it cannot be changed. Throw <see cref="GatewayException"/> when refused.
    /// </summary>
    Task SubmitEvidenceAsync(string reference, DisputeEvidence evidence, CancellationToken ct = default);
}
