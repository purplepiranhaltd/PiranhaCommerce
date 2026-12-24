namespace PiranhaCommerce.Web.Shop;

/// <summary>A message and the form values to put back, carried to the next page as one tamper-proof, short-lived token in the address (<c>?f=</c>).</summary>
public sealed record Flash(string? Error, string? Info = null, Dictionary<string, string>? Values = null);
