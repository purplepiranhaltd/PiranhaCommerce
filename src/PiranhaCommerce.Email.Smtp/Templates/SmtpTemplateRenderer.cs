using System.Text.Encodings.Web;
using Fluid;

namespace PiranhaCommerce.Email.Smtp;

/// <summary>
/// Liquid, through Fluid: a templating language with loops and conditions but no way to run code or reach the file system, so staff
/// who edit templates cannot turn the admin into code execution. Variables are only what the email's descriptor lists.
/// HTML bodies HTML-encode every variable (a product name with markup in it cannot inject any); text and subject do not.
/// </summary>
public static class SmtpTemplateRenderer
{
    private static readonly FluidParser Parser = new();

    /// <summary>Null when it parses; otherwise why not.</summary>
    public static string? Check(string source) => Parser.TryParse(source, out _, out var error) ? null : error;

    public static async Task<string> RenderAsync(string source, IReadOnlyDictionary<string, object?> variables, bool html)
    {
        if (!Parser.TryParse(source, out var template, out var error)) throw new FormatException(error);
        // A runaway template (a loop over a loop, or one that builds a huge string) is stopped instead of hanging a request.
        var context = new TemplateContext(TemplateOptions.Default) { MaxSteps = 20_000, MaxOutputSize = 1_000_000 };
        foreach (var (name, value) in variables)
            if (Plain(value) is { } plain) context.SetValue(name, plain); // a missing value is simply undefined: false in a condition, empty when printed
        return await template.RenderAsync(context, html ? HtmlEncoder.Default : NullEncoder.Default);
    }

    /// <summary>One-line, bounded: a value that contained a line break could otherwise start another mail header.</summary>
    public static string OneLine(string subject)
    {
        var line = subject.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return line.Length <= 250 ? line : line[..250];
    }

    // Fluid reads dictionaries and lists best as the concrete types: copy whatever the sender gave into those.
    private static object? Plain(object? value) => value switch
    {
        null => null,
        string or bool or int or long or double or decimal => value,
        IReadOnlyDictionary<string, object?> d => d.ToDictionary(kv => kv.Key, kv => Plain(kv.Value)),
        System.Collections.IEnumerable list => list.Cast<object?>().Select(Plain).ToList(),
        _ => value.ToString(),
    };
}
