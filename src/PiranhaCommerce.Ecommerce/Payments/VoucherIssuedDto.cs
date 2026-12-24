namespace PiranhaCommerce.Ecommerce;

/// <param name="Code">The full code. It is not stored and cannot be shown again.</param>
public sealed record VoucherIssuedDto(VoucherDto Voucher, string Code);
