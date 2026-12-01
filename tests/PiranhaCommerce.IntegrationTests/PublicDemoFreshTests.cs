using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Ecommerce;
using PiranhaCommerce.Web.SampleData;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>A new public demo: the shoppers are made with no sign-in at all, and their reviews are still there.</summary>
public class PublicDemoFreshTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    [Fact]
    public async Task A_new_demo_has_reviews_but_no_shopper_who_can_sign_in()
    {
        using var closed = factory.WithWebHostBuilder(h => h.UseSetting("PiranhaCommerce:SampleData:ShopperSignIn", "false"));
        await closed.Services.GetRequiredService<SampleDataSeeder>().SeedAsync();
        await using var scope = closed.Services.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<ICustomerAccountService>();
        foreach (var email in new[] { "demo@example.com", "maya@example.com", "jess@example.com" })
            Assert.Equal(SignInStatus.Invalid, (await accounts.SignInAsync(email, "Demo-Passw0rd!", null)).Status);
        var lipstick = await scope.ServiceProvider.GetRequiredService<PiranhaCommerce.Catalog.IProductService>().GetBySlugAsync("velvet-matte-lipstick");
        Assert.Equal(3, (await scope.ServiceProvider.GetRequiredService<IReviewService>().SummaryAsync(lipstick!.Id))!.Count);
    }
}
