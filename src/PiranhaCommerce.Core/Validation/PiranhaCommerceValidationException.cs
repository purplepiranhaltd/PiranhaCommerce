namespace PiranhaCommerce.Core.Validation;

/// <summary>Thrown by services when input is invalid. API maps it to 400 ValidationProblem; admin shows the messages.</summary>
public sealed class PiranhaCommerceValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;

    public PiranhaCommerceValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] }) { }
}
