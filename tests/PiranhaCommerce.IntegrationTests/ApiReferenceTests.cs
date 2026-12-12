using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>The OpenAPI document and the interactive reference page built on it.</summary>
public class ApiReferenceTests(ApiReferenceTests.OnFactory on, ApiReferenceTests.OffFactory off)
    : IClassFixture<ApiReferenceTests.OnFactory>, IClassFixture<ApiReferenceTests.OffFactory>
{
    public sealed class OnFactory : PiranhaCommerceFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("PiranhaCommerce:Api:Reference", "true");
        }
    }

    public sealed class OffFactory : PiranhaCommerceFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("PiranhaCommerce:Api:Reference", "false");
        }
    }

    [Fact]
    public async Task The_document_is_named_and_says_how_to_sign_in()
    {
        var client = on.CreateClient();
        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal("PiranhaCommerce API", doc.RootElement.GetProperty("info").GetProperty("title").GetString());
        var bearer = doc.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
        Assert.True(doc.RootElement.GetProperty("security").GetArrayLength() > 0);

        // Signing in needs no token; an ordinary endpoint inherits the requirement.
        var paths = doc.RootElement.GetProperty("paths");
        Assert.Equal(0, paths.GetProperty("/api/v1/auth/token").GetProperty("post").GetProperty("security").GetArrayLength());
        Assert.False(paths.GetProperty("/api/v1/products").GetProperty("get").TryGetProperty("security", out var own) && own.GetArrayLength() == 0);
    }

    [Fact]
    public async Task The_reference_page_is_served_when_turned_on_and_needs_no_sign_in()
    {
        var page = await on.CreateClient().GetAsync("/scalar");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("PiranhaCommerce API", await page.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_reference_page_is_not_there_when_turned_off_but_the_document_still_is()
    {
        var client = off.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/scalar")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/openapi/v1.json")).StatusCode);
    }
}
