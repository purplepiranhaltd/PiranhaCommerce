using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Catalog;

/// <summary>
/// Lets another package add columns to the product import and export (the online store adds <c>published</c>, <c>tax_class</c> and <c>weight_grams</c>),
/// so a channel's data travels with the catalogue file without the catalogue knowing about the channel.
/// </summary>
public interface IProductImportExtension
{
    /// <summary>Column names: lower case letters, digits and underscores, unique across every extension and the catalogue's own.</summary>
    IReadOnlyList<string> Columns { get; }

    /// <summary>The cells for each product, in <see cref="Columns"/> order. A product left out of the result gets empty cells.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<string?>>> ExportAsync(IReadOnlyCollection<Guid> productIds, CancellationToken ct = default);

    /// <summary>
    /// Applies the cells of one row. <paramref name="cells"/> holds only the columns that had something in them: a value, or null when the cell said
    /// <c>[clear]</c>. Throws <see cref="PiranhaCommerceValidationException"/> for a value that cannot be used; the whole row is then undone.
    /// </summary>
    Task ImportAsync(Guid productId, IReadOnlyDictionary<string, string?> cells, bool created, CancellationToken ct = default);
}
