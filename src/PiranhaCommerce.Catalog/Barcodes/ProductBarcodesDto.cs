namespace PiranhaCommerce.Catalog;

public sealed record ProductBarcodesDto(Guid ProductId, IReadOnlyList<ProductBarcodeDto> Barcodes);
