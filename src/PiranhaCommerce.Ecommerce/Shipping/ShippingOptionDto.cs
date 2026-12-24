namespace PiranhaCommerce.Ecommerce;

/// <summary>A shipping method a basket can use for a destination, with what it would cost.</summary>
public sealed record ShippingOptionDto(Guid Id, string Name, decimal Price);
