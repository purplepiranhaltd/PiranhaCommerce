using System.Text.Json;
using System.Text.Json.Serialization;
using PiranhaCommerce.Core.Events;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Webhooks;

/// <summary>Writes events into the current transaction. See <see cref="IEventPublisher"/>.</summary>
internal sealed class EventPublisher(PiranhaCommerceDbContext db, TimeProvider? time = null) : IEventPublisher
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public void Publish(string type, object data) => db.Add(new WebhookEvent
    {
        Type = type, OccurredUtc = (time ?? TimeProvider.System).GetUtcNow(), Payload = JsonSerializer.Serialize(data, Json),
    });
}
