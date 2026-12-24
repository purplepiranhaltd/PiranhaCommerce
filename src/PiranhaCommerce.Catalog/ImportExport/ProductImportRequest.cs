namespace PiranhaCommerce.Catalog;

/// <param name="DryRun">Only check: nothing is saved, whatever the result.</param>
/// <param name="SkipInvalid">Save the rows that are fine even when others are not. Otherwise one bad row means nothing is saved.</param>
/// <param name="Actor">Recorded on stock movements.</param>
/// <param name="CanAdjustStock">False to refuse a stock column. It is also refused when the member of staff calling may not adjust stock at the default location.</param>
public sealed record ProductImportRequest(bool DryRun = false, bool SkipInvalid = false, string? Actor = null, bool CanAdjustStock = true);
