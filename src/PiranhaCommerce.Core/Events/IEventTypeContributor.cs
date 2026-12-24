namespace PiranhaCommerce.Core.Events;

/// <summary>A package registers one of these to list the event types it publishes.</summary>
public interface IEventTypeContributor
{
    IEnumerable<EventTypeInfo> GetEventTypes();
}
