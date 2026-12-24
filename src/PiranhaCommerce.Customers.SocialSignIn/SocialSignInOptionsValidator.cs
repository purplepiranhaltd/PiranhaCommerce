using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace PiranhaCommerce.Customers.SocialSignIn;

public sealed partial class SocialSignInOptionsValidator : IValidateOptions<SocialSignInOptions>
{
    [GeneratedRegex("^[a-z0-9-]{1,40}$")]
    private static partial Regex Name();

    public ValidateOptionsResult Validate(string? name, SocialSignInOptions o)
    {
        var errors = new List<string>();
        foreach (var (key, p) in o.Providers)
        {
            if (!Name().IsMatch(key.ToLowerInvariant())) errors.Add($"Social provider \"{key}\": the name may only use letters, digits and dashes.");
            if (!Uri.TryCreate(p.Authority, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps) errors.Add($"Social provider \"{key}\": Authority must be an https address.");
            if (p.ClientIds.Count == 0 || p.ClientIds.Any(string.IsNullOrWhiteSpace)) errors.Add($"Social provider \"{key}\": set ClientIds to your app's client id(s), so tokens made for other apps are refused.");
        }
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
