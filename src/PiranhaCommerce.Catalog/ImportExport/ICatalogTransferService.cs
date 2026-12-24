using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog;

public interface ICatalogTransferService
{
    /// <summary>Writes every product (and variant) as CSV, UTF-8 with a byte order mark so Excel reads it. <paramref name="search"/> narrows it by name or SKU.</summary>
    Task ExportProductsAsync(Stream output, string? search, CancellationToken ct = default);

    /// <summary>
    /// Creates and updates products from a CSV file. Rows are checked first, in a transaction that is rolled back; only if every row is fine (or
    /// <see cref="ProductImportRequest.SkipInvalid"/> is set) are they applied for real, each row on its own. A file that cannot be read at all is a validation error.
    /// </summary>
    [RequiresPermission(Permissions.CatalogEdit)]
    Task<ProductImportResultDto> ImportProductsAsync(Stream csv, ProductImportRequest request, CancellationToken ct = default);
}
