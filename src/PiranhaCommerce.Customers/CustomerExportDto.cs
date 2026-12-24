namespace PiranhaCommerce.Customers;

public sealed record CustomerExportDto(
    DateTimeOffset ExportedUtc, CustomerDto Customer, IReadOnlyList<AddressDto> Addresses, bool HasSignIn, IReadOnlyList<SignInEventDto> SignInHistory,
    IReadOnlyDictionary<string, object?> Sections, IReadOnlyList<string>? Groups = null, bool TwoFactorEnabled = false);
