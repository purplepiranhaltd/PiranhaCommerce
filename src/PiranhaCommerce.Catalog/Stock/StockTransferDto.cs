namespace PiranhaCommerce.Catalog;

public sealed record StockTransferDto(
    Guid Id, long Number, string Reference, Guid FromLocationId, string FromCode, Guid ToLocationId, string ToCode, StockTransferStatus Status, string? Note,
    DateTimeOffset SentUtc, string? SentBy, DateTimeOffset? ReceivedUtc, string? ReceivedBy, DateTimeOffset? CancelledUtc, string? CancelledBy,
    bool HasDiscrepancy, IReadOnlyList<StockTransferLineDto> Lines);
