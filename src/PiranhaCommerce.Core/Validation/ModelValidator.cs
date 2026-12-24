using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Core.Validation;

public static class ModelValidator
{
    /// <summary>Validates DataAnnotations on <paramref name="model"/> (including nested via IValidatableObject); throws on failure.</summary>
    public static void ValidateOrThrow(object model)
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true))
            return;

        var errors = results
            .SelectMany(r => (r.MemberNames.Any() ? r.MemberNames : [""]).Select(m => (Member: m, r.ErrorMessage)))
            .GroupBy(x => x.Member)
            .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage ?? "Invalid value.").ToArray());
        throw new PiranhaCommerceValidationException(errors);
    }
}
