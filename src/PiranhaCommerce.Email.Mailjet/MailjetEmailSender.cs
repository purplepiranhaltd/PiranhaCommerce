using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Email.Mailjet;

public sealed class MailjetEmailOptions
{
    public const string SectionName = "PiranhaCommerce:Email:Mailjet";

    /// <summary>The API key (public) of the Mailjet account.</summary>
    public string? ApiKey { get; set; }

    /// <summary>The secret key (private). Keep it out of source control: use a secret or an environment variable.</summary>
    public string? SecretKey { get; set; }

    /// <summary>The sender address. Mailjet only sends from an address or domain you have validated there.</summary>
    public string? FromAddress { get; set; }
    public string? FromName { get; set; }
    public string? ReplyToAddress { get; set; }

    /// <summary>Which Mailjet template each email uses: the email's key (for example <c>order.confirmation</c>) and the template's numeric id in Mailjet. An email with no entry is not sent.</summary>
    public Dictionary<string, long> Templates { get; set; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Subject lines to send in place of the template's own, by email key. Normally leave this empty and keep the subject in the Mailjet template.
    /// A subject is plain text: it cannot use the template language here.
    /// </summary>
    public Dictionary<string, string> Subjects { get; set; } = new(StringComparer.Ordinal);

    /// <summary>Where Mailjet reports a mistake in a template (a bad variable name, say). Optional. The email is not delivered when its template has such a mistake.</summary>
    public string? TemplateErrorReportingAddress { get; set; }

    public string BaseUrl { get; set; } = "https://api.mailjet.com";
    public int TimeoutSeconds { get; set; } = 20;
}

/// <summary>
/// Sends each platform email as a Mailjet template: the words live in Mailjet, and the message is just a template id (chosen by the email's key) and the data.
/// Variables are sent as JSON, so a template can use the names listed for each email, and loops over lists such as an order's lines.
/// </summary>
public sealed class MailjetEmailPlugin : IPiranhaCommercePlugin
{
    public const string HttpClientName = "PiranhaCommerce.Email.Mailjet";

    public PluginInfo Info { get; } = new("PiranhaCommerce.Email.Mailjet", "Mailjet email", "0.1.0", "Sends platform email with Mailjet templates.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddOptions<MailjetEmailOptions>().BindConfiguration(MailjetEmailOptions.SectionName);
        services.AddHttpClient(HttpClientName).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddScoped<IEmailSender, MailjetEmailSender>();
        services.AddSingleton<PiranhaCommerce.Api.IApiEndpointContributor, MailjetTemplateEndpoints>();
    }
}

public sealed class MailjetEmailSender(IHttpClientFactory http, IOptions<MailjetEmailOptions> options, ILogger<MailjetEmailSender> logger) : IEmailSender, IConfigurableEmailSender
{
    private MailjetEmailOptions Options => options.Value;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Options.ApiKey) && !string.IsNullOrWhiteSpace(Options.SecretKey) && !string.IsNullOrWhiteSpace(Options.FromAddress);

    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var o = Options;
        if (!IsConfigured) throw new EmailNotDeliverableException("Mailjet is not configured: PiranhaCommerce:Email:Mailjet needs ApiKey, SecretKey and FromAddress.");
        if (!IsAddress(o.FromAddress)) throw new EmailNotDeliverableException("Mailjet is not configured: FromAddress is not a valid address.");
        if (!IsAddress(message.To) || message.To.Contains(',') || message.To.Contains(';')) throw new EmailNotDeliverableException("The recipient is not a single valid email address.");
        if (UndeliverableAddress.IsUndeliverable(message.To))
        {
            logger.LogInformation("Email not sent: the recipient address can never deliver.");
            return;
        }
        if (!o.Templates.TryGetValue(message.TemplateKey, out var templateId))
            throw new EmailNotDeliverableException($"No Mailjet template is set for \"{message.TemplateKey}\". Add its id under PiranhaCommerce:Email:Mailjet:Templates.");

        var body = Build(o, message, templateId);
        using var request = new HttpRequestMessage(HttpMethod.Post, o.BaseUrl.TrimEnd('/') + "/v3.1/send") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{o.ApiKey}:{o.SecretKey}")));

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, o.TimeoutSeconds)));
        HttpResponseMessage response;
        try { response = await http.CreateClient(MailjetEmailPlugin.HttpClientName).SendAsync(request, timeout.Token); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new InvalidOperationException("Mailjet did not answer in time."); }
        catch (HttpRequestException ex) { throw new InvalidOperationException("Could not reach Mailjet: " + ex.Message); }

        using (response)
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            var (status, error) = Outcome(response.StatusCode, text);
            if (error is null) { logger.LogInformation("Email sent through Mailjet."); return; }
            // 4xx (other than too many requests or a timeout) will fail the same way again until something is changed: a key, a template id, an address.
            if (status is >= 400 and < 500 && status is not 408 and not 429) throw new EmailNotDeliverableException(error);
            throw new InvalidOperationException(error);
        }
    }

    /// <summary>The JSON for one message. Null values are left out: a variable that is missing is simply empty in the template.</summary>
    internal static string Build(MailjetEmailOptions o, EmailMessage message, long templateId)
    {
        var m = new JsonObject
        {
            ["From"] = Address(o.FromAddress!, o.FromName),
            ["To"] = new JsonArray(Address(message.To, null)),
            ["TemplateID"] = templateId,
            ["TemplateLanguage"] = true,
            ["Variables"] = Variables(message.Variables),
        };
        if (!string.IsNullOrWhiteSpace(o.ReplyToAddress)) m["ReplyTo"] = Address(o.ReplyToAddress, null);
        if (o.Subjects.TryGetValue(message.TemplateKey, out var subject) && !string.IsNullOrWhiteSpace(subject)) m["Subject"] = OneLine(subject);
        if (!string.IsNullOrWhiteSpace(o.TemplateErrorReportingAddress)) m["TemplateErrorReporting"] = Address(o.TemplateErrorReportingAddress, null);
        return new JsonObject { ["Messages"] = new JsonArray(m) }.ToJsonString();
    }

    private static JsonObject Address(string email, string? name)
    {
        var a = new JsonObject { ["Email"] = email.Trim() };
        if (!string.IsNullOrWhiteSpace(name)) a["Name"] = OneLine(name);
        return a;
    }

    private static string OneLine(string s) => s.Replace('\r', ' ').Replace('\n', ' ').Trim();

    private static JsonObject Variables(IReadOnlyDictionary<string, object?>? variables)
    {
        var result = new JsonObject();
        foreach (var (name, value) in variables ?? new Dictionary<string, object?>())
            if (Node(value) is { } node) result[name] = node;
        return result;
    }

    private static JsonNode? Node(object? value) => value switch
    {
        null => null,
        JsonElement e when e.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonElement e => JsonNode.Parse(e.GetRawText()),
        IReadOnlyDictionary<string, object?> d => Variables(d),
        System.Collections.IEnumerable list and not string => new JsonArray(list.Cast<object?>().Select(Node).Where(n => n is not null).ToArray()),
        _ => JsonSerializer.SerializeToNode(value),
    };

    /// <summary>Success (null error), or what to tell staff. Never repeats the request, which holds the customer's data.</summary>
    internal static (int Status, string? Error) Outcome(HttpStatusCode code, string body)
    {
        var status = (int)code;
        string? detail = null;
        try
        {
            var root = JsonNode.Parse(body);
            // One message was sent, so one entry; an error can be on the whole call or on the message.
            var errors = (root?["Messages"]?[0]?["Errors"] ?? root?["Errors"]) as JsonArray;
            if (errors is { Count: > 0 } && errors[0] is JsonObject first)
            {
                detail = $"{first["ErrorCode"]}: {first["ErrorMessage"]}";
                if (first["StatusCode"]?.GetValue<int>() is { } inner && status is >= 200 and < 300) status = inner;
            }
            else if (root?["ErrorMessage"] is { } message) detail = $"{root["ErrorCode"]}: {message}";
            else if (status is >= 200 and < 300 && root?["Messages"]?[0]?["Status"]?.GetValue<string>() is { } s && s != "success") detail = "Mailjet reported " + s + ".";
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException) { /* not JSON: the status says enough */ }

        if (detail is null && status is >= 200 and < 300) return (status, null);
        detail ??= "Mailjet answered " + status + ".";
        if (status is >= 200 and < 300) status = 400; // the call worked but the message was refused
        return (status, detail.Length > 400 ? detail[..400] : detail);
    }

    private static bool IsAddress(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || !MailAddress.TryCreate(text.Trim(), out var a)) return false;
        var at = a.Address.LastIndexOf('@');
        return at > 0 && at < a.Address.Length - 1 && a.Address == text.Trim();
    }
}
