using PiranhaCommerce.Api.Auth;

namespace PiranhaCommerce.Customers;

public sealed record RegisteredDto(ProfileDto Profile, TokenResponse Token);
