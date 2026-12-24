namespace PiranhaCommerce.Ecommerce;

/// <param name="Headers">Header names are matched case-insensitively.</param>
/// <param name="Body">The exact bytes received. A signature is over these, so do not re-serialise them.</param>
public sealed record GatewayWebhookRequest(IReadOnlyDictionary<string, string> Headers, byte[] Body);
