namespace PiranhaCommerce.Catalog;

/// <param name="Applied">Whether anything was saved.</param>
public sealed record ProductImportResultDto(
    bool DryRun, bool Applied, int Rows, int Created, int Updated, int Failed, IReadOnlyList<ProductImportRowDto> Results);
