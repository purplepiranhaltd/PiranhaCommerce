using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>A stand-in gateway: signs webhooks with an HMAC like real ones do, so the host's handling can be tested end to end.</summary>
public sealed class TestGateway : IRefundingGateway, IDisputeEvidenceGateway
{
    /// <summary>Evidence sent through this gateway: (dispute reference, evidence). A reference starting dp_refuse is refused.</summary>
    public static readonly System.Collections.Concurrent.ConcurrentQueue<(string Reference, DisputeEvidence Evidence)> Evidence = new();

    public Task SubmitEvidenceAsync(string reference, DisputeEvidence evidence, CancellationToken ct = default)
    {
        if (reference.StartsWith("dp_refuse", StringComparison.Ordinal)) throw new GatewayException("testpay refused the evidence");
        Evidence.Enqueue((reference, evidence));
        return Task.CompletedTask;
    }

    public const string Secret = "test-gateway-secret";
    public string Name => "testpay";
    public string DisplayName => "Test gateway";

    public Task<GatewaySession> StartAsync(GatewayStartRequest request, CancellationToken ct = default)
        => Task.FromResult(new GatewaySession($"https://pay.example/session/{request.OrderId:N}?amount={request.Amount:0.00}", "sess_" + request.OrderId.ToString("N")[..8]));

    public Task<IReadOnlyList<GatewayEvent>> ReadWebhookAsync(GatewayWebhookRequest request, CancellationToken ct = default)
    {
        if (!request.Headers.TryGetValue("X-Test-Signature", out var signature) || !CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(signature), Encoding.ASCII.GetBytes(Sign(request.Body))))
            throw new GatewayWebhookRejectedException("bad signature");
        var e = JsonSerializer.Deserialize<WireEvent>(request.Body, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        IReadOnlyList<GatewayEvent> events = e.Type == "ignored" ? [] :
            [new GatewayEvent(e.Type switch
            {
                "refund" => GatewayEventKind.RefundConfirmed,
                "dispute-opened" => GatewayEventKind.DisputeOpened,
                "dispute-won" => GatewayEventKind.DisputeWon,
                "dispute-lost" => GatewayEventKind.DisputeLost,
                "refund-failed" => GatewayEventKind.RefundFailed,
                _ => GatewayEventKind.PaymentConfirmed,
            }, e.OrderId, e.Amount, e.Currency, e.Reference, e.Detail, e.Type == "dispute-opened" ? new DateTimeOffset(2030, 1, 15, 0, 0, 0, TimeSpan.Zero) : null, e.Fee)];
        return Task.FromResult(events);
    }

    /// <summary>A refund of 0.07 stays pending, 0.13 is refused; anything else succeeds. The refund id comes from the idempotency key, so a repeat is the same refund.</summary>
    public Task<GatewayRefund> RefundAsync(GatewayRefundRequest request, CancellationToken ct = default)
    {
        if (request.Amount == 0.13m) throw new GatewayException("testpay refused the refund (secret internal detail)");
        var id = "re_" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.IdempotencyKey)))[..12];
        var pending = request.Amount == 0.07m;
        return Task.FromResult(new GatewayRefund(id, pending ? "pending" : "succeeded", !pending, request.Amount, request.Currency));
    }

    public static string Sign(byte[] body) => Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret), body));
    public sealed record WireEvent(string Type, Guid OrderId, decimal Amount, string Currency, string Reference, string? Detail = null, decimal? Fee = null);
}
