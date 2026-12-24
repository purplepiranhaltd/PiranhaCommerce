namespace PiranhaCommerce.Core.Events;

/// <summary>One kind of event a package can send, listed so an administrator can choose which ones an endpoint receives.</summary>
public sealed record EventTypeInfo(string Type, string Description);
