namespace PiranhaCommerce.Customers;

public sealed record CustomerDto(
    Guid Id, string Email, string? FirstName, string? LastName, string? Phone, string? Notes, bool Active,
    DateTimeOffset CreatedUtc, DateTimeOffset? UpdatedUtc)
{
    /// <summary>First and last name when present, otherwise the email.</summary>
    public string DisplayName => string.Join(' ', new[] { FirstName, LastName }.Where(n => !string.IsNullOrWhiteSpace(n))) is { Length: > 0 } n ? n : Email;
}
