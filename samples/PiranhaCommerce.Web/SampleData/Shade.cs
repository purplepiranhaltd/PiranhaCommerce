namespace PiranhaCommerce.Web.SampleData;

/// <summary>One variant of a sample product: a shade (or a size). <see cref="Price"/> empty means the product's price.</summary>
internal sealed record Shade(string Name, string Hex, int Stock, decimal? Price = null);
