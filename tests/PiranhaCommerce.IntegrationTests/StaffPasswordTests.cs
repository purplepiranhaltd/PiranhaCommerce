using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.IntegrationTests;

public class StaffPasswordTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private const string NewPassword = "Another-Passw0rd!";

    private async Task<T> WithAsync<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private Task<bool> ChangeAsync(Guid id, string current, string next) =>
        WithAsync<IStaffSecurityService, bool>(async s => { await s.ChangePasswordAsync(id, current, next); return true; });

    private async Task<CredentialStatus> SignInStatusAsync(string email, string password) =>
        (await WithAsync<ICredentialChecker, CredentialResult>(c => c.CheckAsync(email, password))).Status;

    [Fact]
    public async Task Changing_your_password_needs_the_current_one_and_a_strong_enough_new_one()
    {
        var me = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);

        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => ChangeAsync(me.UserId, "Not-my-Passw0rd!", NewPassword));
        var failed = await WithAsync<UserManager<PiranhaCommerceUser>, int>(async u => (await u.FindByIdAsync(me.UserId.ToString()))!.AccessFailedCount);
        Assert.Equal(1, failed); // a wrong guess here counts like one at the sign-in page
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => ChangeAsync(me.UserId, me.Password, "short"));
        Assert.Equal(CredentialStatus.Valid, await SignInStatusAsync(me.Email, me.Password));

        await ChangeAsync(me.UserId, me.Password, NewPassword);
        Assert.Equal(CredentialStatus.Valid, await SignInStatusAsync(me.Email, NewPassword));
        Assert.Equal(CredentialStatus.Invalid, await SignInStatusAsync(me.Email, me.Password));
    }

    [Fact]
    public async Task A_new_password_can_be_set_for_someone_else_and_lifts_their_lockout()
    {
        var staff = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);

        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => WithAsync<IStaffAdminService, StaffUserDto?>(s => s.SetPasswordAsync(staff.UserId, "short")));
        Assert.Equal(CredentialStatus.Valid, await SignInStatusAsync(staff.Email, staff.Password));

        for (var i = 0; i < 5; i++) await SignInStatusAsync(staff.Email, "Wrong-Passw0rd!");
        Assert.Equal(CredentialStatus.LockedOut, await SignInStatusAsync(staff.Email, staff.Password));

        Assert.NotNull(await WithAsync<IStaffAdminService, StaffUserDto?>(s => s.SetPasswordAsync(staff.UserId, NewPassword)));
        Assert.Equal(CredentialStatus.Valid, await SignInStatusAsync(staff.Email, NewPassword));
        Assert.Equal(CredentialStatus.Invalid, await SignInStatusAsync(staff.Email, staff.Password));
    }

    [Fact]
    public async Task Nobody_sets_their_own_password_without_the_current_one_and_an_api_key_never_gets_one()
    {
        var me = await factory.CreateStaffWithRoleAsync(Permissions.StaffManage);
        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(async () =>
        {
            using var scope = factory.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<StaffCaller>().UserId = me.UserId;
            await scope.ServiceProvider.GetRequiredService<IStaffAdminService>().SetPasswordAsync(me.UserId, NewPassword);
        });

        var address = "key" + Guid.NewGuid().ToString("N")[..8] + ApiKeyFormat.ServiceDomain;
        using var keyScope = factory.Services.CreateScope();
        var users = keyScope.ServiceProvider.GetRequiredService<UserManager<PiranhaCommerceUser>>();
        var key = new PiranhaCommerceUser { UserName = address, Email = address };
        Assert.True((await users.CreateAsync(key)).Succeeded);
        Assert.Null(await WithAsync<IStaffAdminService, StaffUserDto?>(s => s.SetPasswordAsync(key.Id, NewPassword)));
    }

    [Fact]
    public async Task The_password_page_changes_it_and_keeps_the_person_signed_in()
    {
        var me = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);
        var browser = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(browser, "/admin/login", "login", ("Input.Email", me.Email), ("Input.Password", me.Password))).StatusCode);

        var mismatch = await PostAsync(browser, "/admin/account/password", "change-password", ("Input.Current", me.Password), ("Input.New", NewPassword), ("Input.Again", NewPassword + "x"));
        var refused = await mismatch.Content.ReadAsStringAsync();
        Assert.Contains("not the same", refused);
        Assert.DoesNotContain(NewPassword, refused); // never written back into the page

        var changed = await PostAsync(browser, "/admin/account/password", "change-password", ("Input.Current", me.Password), ("Input.New", NewPassword), ("Input.Again", NewPassword));
        Assert.Contains("Your password is changed.", await changed.Content.ReadAsStringAsync());
        Assert.Contains(changed.Headers.GetValues("Set-Cookie"), c => c.StartsWith(".PiranhaCommerce.Admin=", StringComparison.Ordinal)); // the sign-in is renewed
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/admin/account/security")).StatusCode);
        Assert.Equal(CredentialStatus.Valid, await SignInStatusAsync(me.Email, NewPassword));
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient browser, string address, string form, params (string Name, string Value)[] fields)
    {
        var page = await (await browser.GetAsync(address)).Content.ReadAsStringAsync();
        var token = Regex.Match(page, "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var values = fields.Select(f => KeyValuePair.Create(f.Name, f.Value))
            .Append(KeyValuePair.Create("__RequestVerificationToken", token))
            .Append(KeyValuePair.Create("_handler", form));
        return await browser.PostAsync(address, new FormUrlEncodedContent(values));
    }
}
