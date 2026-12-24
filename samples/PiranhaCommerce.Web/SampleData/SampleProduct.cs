namespace PiranhaCommerce.Web.SampleData;

/// <param name="Kind">Which picture to draw (see <see cref="SampleImages"/>).</param>
/// <param name="Colours">For a product without shades: the colours shown in its picture.</param>
/// <param name="Stock">For a product without shades: how many are on the shelf.</param>
internal sealed record SampleProduct(
    string Slug, string Name, string Sku, decimal Price, string Category, string Kind, string Description, int WeightGrams,
    IReadOnlyList<Shade>? Shades = null, string OptionName = "Shade", int Stock = 0, IReadOnlyList<string>? Colours = null);
