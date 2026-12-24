namespace PiranhaCommerce.Ecommerce;

public sealed record VoucherDetailDto(VoucherDto Voucher, IReadOnlyList<VoucherEntryDto> Entries);
