using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Ecommerce;
using PiranhaCommerce.Web.SampleData;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>A sample shop that others can reach: nobody can use the sample shoppers' public password, and the notice says it is a demo.</summary>
public class PublicDemoTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private const string Email = "demo@example.com";
    private const string Password = "Demo-Passw0rd!";

    private static async Task<T> InScope<T>(WebApplicationFactory<Program> host, Func<IServiceProvider, Task<T>> work)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    private static Task<SignInResult> SignIn(WebApplicationFactory<Program> host) =>
        InScope(host, sp => sp.GetRequiredService<ICustomerAccountService>().SignInAsync(Email, Password, null));

    private static Task<int> Reviews(WebApplicationFactory<Program> host) =>
        InScope(host, async sp =>
        {
            var lipstick = await sp.GetRequiredService<PiranhaCommerce.Catalog.IProductService>().GetBySlugAsync("velvet-matte-lipstick");
            return (await sp.GetRequiredService<IReviewService>().SummaryAsync(lipstick!.Id))!.Count;
        });

    [Fact]
    public async Task Turning_sample_sign_in_off_closes_the_shared_accounts_and_keeps_their_reviews()
    {
        // As it was first deployed: the shoppers can sign in, and someone has, and has changed the name.
        using var open = factory.WithWebHostBuilder(h => h.UseSetting("PiranhaCommerce:SampleData:ShopperSignIn", "true"));
        await open.Services.GetRequiredService<SampleDataSeeder>().SeedAsync();
        var before = await SignIn(open);
        Assert.Equal(SignInStatus.Valid, before.Status);
        var id = before.CustomerId!.Value;
        await InScope(open, sp => sp.GetRequiredService<ICustomerAccountService>().UpdateProfileAsync(id, new ProfileInput { FirstName = "Changed", Phone = "123" }));
        var reviews = await Reviews(open);
        Assert.Equal(3, reviews);

        using var closed = factory.WithWebHostBuilder(h => h.UseSetting("PiranhaCommerce:SampleData:ShopperSignIn", "false"));
        for (var start = 0; start < 2; start++) await closed.Services.GetRequiredService<SampleDataSeeder>().SeedAsync(); // every start

        Assert.Equal(SignInStatus.Invalid, (await SignIn(closed)).Status);
        Assert.False(await InScope(closed, sp => sp.GetRequiredService<ICustomerAccountService>().IsSessionCurrentAsync(id, before.SessionVersion))); // whoever was signed in no longer is
        var profile = await InScope(closed, sp => sp.GetRequiredService<ICustomerAccountService>().GetProfileAsync(id));
        Assert.Equal(("Demo", "Shopper", (string?)null), (profile!.FirstName, profile.LastName, profile.Phone));
        Assert.Equal(reviews, await Reviews(closed));
    }

    [Fact]
    public async Task The_demo_notice_shows_only_when_it_is_set()
    {
        const string Notice = "This is a demonstration shop.";
        Assert.DoesNotContain(Notice, await factory.CreateClient().GetStringAsync("/"));
        using var demo = factory.WithWebHostBuilder(h => h.UseSetting("PiranhaCommerce:Shop:DemoNotice", "true"));
        Assert.Contains(Notice, await demo.CreateClient().GetStringAsync("/"));
    }
}
