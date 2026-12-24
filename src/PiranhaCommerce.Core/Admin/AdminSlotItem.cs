namespace PiranhaCommerce.Core.Admin;

/// <summary>Puts a component (a Razor component type) into a slot. Components receive the slot's parameters.</summary>
public sealed record AdminSlotItem(string Slot, Type ComponentType, int Order = 100);
