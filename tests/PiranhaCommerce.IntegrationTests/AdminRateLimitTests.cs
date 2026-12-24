using System.Net;

namespace PiranhaCommerce.IntegrationTests;

// Its own class, so its own host and its own limit bucket (the test client is one address for every request).
public class AdminRateLimitTests(StrictRateLimitFactory factory) : IClassFixture<StrictRateLimitFactory>
{
    [Fact]
    public async Task Admin_login_posts_are_limited_too_but_reading_pages_is_not()
    {
        var browser = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var form = new Dictionary<string, string> { ["_handler"] = "login", ["Input.Email"] = "x@piranhacommerce.local", ["Input.Password"] = "x" };

        HttpStatusCode last = default;
        for (var i = 0; i < 6; i++)
            last = (await browser.PostAsync("/admin/login", new FormUrlEncodedContent(form))).StatusCode;
        Assert.Equal(HttpStatusCode.TooManyRequests, last);

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/admin/login")).StatusCode);
    }
}
