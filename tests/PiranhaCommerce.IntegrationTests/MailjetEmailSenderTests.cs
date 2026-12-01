using System.Net;
using System.Text;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Email.Mailjet;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>The Mailjet sender, against a stand-in for Mailjet: what it sends, and which failures are worth trying again.</summary>
public class MailjetEmailSenderTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private sealed class FakeMailjet(HttpStatusCode status, string body) : HttpMessageHandler, IHttpClientFactory
    {
        public List<(HttpRequestMessage Request, string Body)> Calls { get; } = [];
        public Exception? Throw { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls.Add((request, request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct)));
            if (Throw is { } ex) throw ex;
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);
    }

    private const string Success = """{"Messages":[{"Status":"success","To":[{"Email":"ada@example.com","MessageUUID":"u","MessageID":1,"MessageHref":"h"}]}]}""";

    private static MailjetEmailSender Sender(FakeMailjet fake, Action<MailjetEmailOptions>? change = null)
    {
        var o = new MailjetEmailOptions { ApiKey = "pub", SecretKey = "priv", FromAddress = "shop@example.com", FromName = "Petalwick" };
        o.Templates["order.confirmation"] = 4242;
        change?.Invoke(o);
        return new MailjetEmailSender(fake, Options.Create(o), NullLogger<MailjetEmailSender>.Instance);
    }

    private static EmailMessage Order(string to = "ada@example.com") => new(to, "order.confirmation", new Dictionary<string, object?>
    {
        ["reference"] = "PC-1001", ["total"] = "20.00", ["discount"] = null, ["paid"] = true, ["count"] = 2,
        ["lines"] = new List<object?> { new Dictionary<string, object?> { ["name"] = "Blue mug", ["quantity"] = 1, ["note"] = null } },
    });

    [Fact]
    public async Task It_posts_the_template_id_and_the_data_with_the_keys_and_leaves_out_what_is_empty()
    {
        var fake = new FakeMailjet(HttpStatusCode.OK, Success);
        await Sender(fake, o => o.ReplyToAddress = "help@example.com").SendAsync(Order());

        var (request, body) = Assert.Single(fake.Calls);
        Assert.Equal("https://api.mailjet.com/v3.1/send", request.RequestUri!.ToString());
        Assert.Equal("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("pub:priv")), request.Headers.Authorization!.ToString());
        var m = JsonNode.Parse(body)!["Messages"]![0]!;
        Assert.Equal(4242, (int)m["TemplateID"]!);
        Assert.True((bool)m["TemplateLanguage"]!);
        Assert.Equal("ada@example.com", (string)m["To"]![0]!["Email"]!);
        Assert.Equal("Petalwick", (string)m["From"]!["Name"]!);
        Assert.Equal("help@example.com", (string)m["ReplyTo"]!["Email"]!);
        Assert.Null(m["Subject"]); // the template's own
        var v = m["Variables"]!;
        Assert.Equal("PC-1001", (string)v["reference"]!);
        Assert.True((bool)v["paid"]!);
        Assert.Equal(2, (int)v["count"]!);
        Assert.Null(v["discount"]); // null is left out
        Assert.Equal("Blue mug", (string)v["lines"]![0]!["name"]!);
        Assert.Null(v["lines"]![0]!["note"]);
    }

    [Fact]
    public async Task A_subject_override_and_error_reporting_are_sent_only_when_set()
    {
        var fake = new FakeMailjet(HttpStatusCode.OK, Success);
        await Sender(fake, o => { o.Subjects["order.confirmation"] = "Your order\r\nBcc: x@evil.test"; o.TemplateErrorReportingAddress = "dev@example.com"; }).SendAsync(Order());
        var m = JsonNode.Parse(fake.Calls[0].Body)!["Messages"]![0]!;
        Assert.DoesNotContain("\n", (string)m["Subject"]!);
        Assert.Equal("dev@example.com", (string)m["TemplateErrorReporting"]!["Email"]!);
    }

    [Fact]
    public async Task Problems_with_the_setup_are_given_up_on_without_calling_mailjet()
    {
        var fake = new FakeMailjet(HttpStatusCode.OK, Success);
        await Assert.ThrowsAsync<EmailNotDeliverableException>(() => Sender(fake, o => o.SecretKey = null).SendAsync(Order()));
        await Assert.ThrowsAsync<EmailNotDeliverableException>(() => Sender(fake, o => o.FromAddress = "nonsense").SendAsync(Order()));
        await Assert.ThrowsAsync<EmailNotDeliverableException>(() => Sender(fake).SendAsync(new EmailMessage("ada@example.com", "some.other", new Dictionary<string, object?>())));
        await Assert.ThrowsAsync<EmailNotDeliverableException>(() => Sender(fake).SendAsync(Order("a@example.com, b@example.com")));
        await Sender(fake).SendAsync(Order("erased@erased.invalid")); // never delivers: skipped quietly
        Assert.Empty(fake.Calls);
        Assert.False(Sender(fake, o => o.ApiKey = "").IsConfigured);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"ErrorCode":"mj-0015","ErrorMessage":"API key authentication/authorization failure.","StatusCode":401}""")]
    [InlineData(HttpStatusCode.BadRequest, """{"Messages":[{"Status":"error","Errors":[{"ErrorCode":"send-0003","StatusCode":400,"ErrorMessage":"Nothing to send."}]}]}""")]
    [InlineData(HttpStatusCode.OK, """{"Messages":[{"Status":"error","Errors":[{"ErrorCode":"mj-0004","StatusCode":400,"ErrorMessage":"Type mismatch."}]}]}""")]
    public async Task A_refusal_that_a_retry_cannot_fix_is_given_up_on_and_names_the_cause_without_the_data(HttpStatusCode status, string body)
    {
        var ex = await Assert.ThrowsAsync<EmailNotDeliverableException>(() => Sender(new FakeMailjet(status, body)).SendAsync(Order()));
        Assert.Contains("-", ex.Message);
        Assert.DoesNotContain("ada@example.com", ex.Message);
        Assert.DoesNotContain("PC-1001", ex.Message);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "")]
    [InlineData(HttpStatusCode.InternalServerError, """{"ErrorIdentifier":"abc","ErrorMessage":"Oops"}""")]
    [InlineData(HttpStatusCode.BadGateway, "<html>bad gateway</html>")]
    public async Task A_busy_or_broken_mailjet_is_tried_again_later(HttpStatusCode status, string body)
    {
        var ex = await Assert.ThrowsAnyAsync<Exception>(() => Sender(new FakeMailjet(status, body)).SendAsync(Order()));
        Assert.IsType<InvalidOperationException>(ex);
    }

    [Fact]
    public async Task No_answer_is_tried_again_later()
    {
        var fake = new FakeMailjet(HttpStatusCode.OK, Success) { Throw = new HttpRequestException("connection refused") };
        await Assert.ThrowsAsync<InvalidOperationException>(() => Sender(fake).SendAsync(Order()));
    }

    [Fact]
    public async Task Staff_can_list_what_to_build_in_mailjet_and_what_is_linked()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClient().GetAsync("/api/v1/email/mailjet/templates")).StatusCode); // not the sender here
        using var host = factory.WithWebHostBuilder(h => h.UseSetting("PiranhaCommerce:Email:Provider", "Mailjet"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.CreateClient().GetAsync("/api/v1/email/mailjet/templates")).StatusCode);
        var staff = host.CreateClient(); // same data, the Mailjet host
        var token = (await (await host.CreateClient().PostAsJsonAsync("/api/v1/auth/token", new PiranhaCommerce.Api.Auth.TokenRequest(PiranhaCommerceFactory.AdminEmail, PiranhaCommerceFactory.AdminPassword))).Content.ReadFromJsonAsync<PiranhaCommerce.Api.Auth.TokenResponse>())!;
        staff.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token.AccessToken);
        var list = (await staff.GetFromJsonAsync<JsonArray>("/api/v1/email/mailjet/templates"))!;
        var confirmation = list.Single(t => (string)t!["key"]! == "order.confirmation")!;
        Assert.Null(confirmation["mailjetTemplateId"]); // nothing linked in the test host
        Assert.Contains(confirmation["variables"]!.AsArray(), v => (string)v!["name"]! == "lines");
    }

    [Fact]
    public void The_plugin_makes_mailjet_the_sender()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        new MailjetEmailPlugin().ConfigureServices(services);
        Assert.Equal(typeof(MailjetEmailSender), services.Last(d => d.ServiceType == typeof(IEmailSender)).ImplementationType);
    }
}
