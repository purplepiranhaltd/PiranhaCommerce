namespace PiranhaCommerce.Ecommerce;

/// <summary>The active tax provider, for the Tax page.</summary>
public sealed record TaxProviderDto(string Key, string Title, string? SettingsPath);
