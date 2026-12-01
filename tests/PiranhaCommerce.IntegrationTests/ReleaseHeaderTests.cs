using System.Reflection;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>A deployment waits for the new build by this header, so the shop's responses must carry it.</summary>
public class ReleaseHeaderTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/admin/login")]
    [InlineData("/shop.css")]
    [InlineData("/no-such-page")]
    public async Task Every_response_says_which_build_produced_it(string path)
    {
        var build = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        Assert.Equal(build, Assert.Single((await factory.CreateClient().GetAsync(path)).Headers.GetValues("X-Release")));
    }
}
