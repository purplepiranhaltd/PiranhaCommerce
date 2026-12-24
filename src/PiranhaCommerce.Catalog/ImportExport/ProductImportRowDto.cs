namespace PiranhaCommerce.Catalog;

/// <param name="Row">The row as a spreadsheet numbers it: the header is row 1, so the first product is row 2.</param>
/// <param name="Action"><c>created</c>, <c>updated</c> or <c>failed</c>; in a check that saves nothing, what would have happened.</param>
public sealed record ProductImportRowDto(int Row, string? Sku, string Action, Guid? ProductId, IReadOnlyList<string> Errors);
