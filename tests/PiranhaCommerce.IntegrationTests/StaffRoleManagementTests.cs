using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.IntegrationTests;

public class StaffRoleManagementTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private static string Unique(string p) => p + Guid.NewGuid().ToString("N")[..8];

    private async Task<T> WithServiceAsync<T>(Func<IStaffAdminService, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<IStaffAdminService>());
    }

    [Fact]
    public async Task A_role_can_be_created_changed_renamed_and_deleted()
    {
        var name = Unique("Packer");
        var role = await WithServiceAsync(s => s.SaveRoleAsync(new StaffRoleInput(name, [Permissions.OrdersView, Permissions.OrdersFulfil])));
        Assert.Equal([Permissions.OrdersFulfil, Permissions.OrdersView], role.Permissions.OrderBy(k => k));

        var renamed = Unique("Dispatcher");
        var changed = await WithServiceAsync(s => s.SaveRoleAsync(new StaffRoleInput(renamed, [Permissions.OrdersView]), name));
        Assert.Equal(renamed, changed.Name);
        Assert.Equal([Permissions.OrdersView], changed.Permissions);
        Assert.Null(await WithServiceAsync(s => s.GetRoleAsync(name)));

        Assert.True(await WithServiceAsync(s => s.DeleteRoleAsync(renamed)));
        Assert.False(await WithServiceAsync(s => s.DeleteRoleAsync(renamed)));
    }

    [Fact]
    public async Task Role_rules_are_enforced()
    {
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => WithServiceAsync(s => s.SaveRoleAsync(new StaffRoleInput("  ", []))));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => WithServiceAsync(s => s.SaveRoleAsync(new StaffRoleInput("Administrator", []))));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => WithServiceAsync(s => s.SaveRoleAsync(new StaffRoleInput(Unique("X"), ["not.a.permission"]))));
        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => WithServiceAsync(s => s.DeleteRoleAsync("Administrator")));

        var name = Unique("Dupe");
        await WithServiceAsync(s => s.SaveRoleAsync(new StaffRoleInput(name, [])));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => WithServiceAsync(s => s.SaveRoleAsync(new StaffRoleInput(name, []))));
    }

    [Fact]
    public async Task A_role_with_people_in_it_cannot_be_deleted()
    {
        var staff = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);
        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => WithServiceAsync(s => s.DeleteRoleAsync(staff.Role)));
    }

    [Fact]
    public async Task The_last_active_administrator_cannot_be_removed_switched_off_or_demoted()
    {
        // Work on a copy of the situation: make the seeded admin the only administrator by switching off any others first.
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PiranhaCommerceUser>>();
        var admins = (await users.GetUsersInRoleAsync(PiranhaCommerceRoles.Administrator)).ToList();
        var only = admins.First(a => a.Email == PiranhaCommerceFactory.AdminEmail);
        var others = admins.Where(a => a.Id != only.Id && a.Active).ToList();
        foreach (var o in others) await WithServiceAsync(s => s.SetActiveAsync(o.Id, false));
        try
        {
            await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => WithServiceAsync(s => s.SetActiveAsync(only.Id, false)));
            await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => WithServiceAsync(s => s.SetRolesAsync(only.Id, [])));
            Assert.True((await WithServiceAsync(s => s.ListStaffAsync())).First(u => u.Id == only.Id).Active);

            // With a second administrator, the first may be demoted.
            var (_, _, second, _) = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);
            await WithServiceAsync(s => s.SetRolesAsync(second, [PiranhaCommerceRoles.Administrator]));
            var demoted = await WithServiceAsync(s => s.SetRolesAsync(only.Id, []));
            Assert.False(demoted!.IsAdministrator);
            await WithServiceAsync(s => s.SetRolesAsync(only.Id, [PiranhaCommerceRoles.Administrator]));
            await WithServiceAsync(s => s.SetRolesAsync(second, []));
        }
        finally
        {
            foreach (var o in others) await WithServiceAsync(s => s.SetActiveAsync(o.Id, true));
        }
    }

    [Fact]
    public async Task Nobody_can_switch_themselves_off()
    {
        var me = await factory.CreateStaffWithRoleAsync(Permissions.StaffManage);
        var colleague = await factory.CreateStaffWithRoleAsync(Permissions.StaffManage);

        async Task<StaffUserDto?> AsMeAsync(Guid target, bool active)
        {
            using var scope = factory.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<StaffCaller>().UserId = me.UserId;
            return await scope.ServiceProvider.GetRequiredService<IStaffAdminService>().SetActiveAsync(target, active);
        }

        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => AsMeAsync(me.UserId, false));
        Assert.True((await WithServiceAsync(s => s.ListStaffAsync())).First(u => u.Id == me.UserId).Active);
        Assert.False((await AsMeAsync(colleague.UserId, false))!.Active);
    }

    [Fact]
    public async Task Nobody_can_give_up_their_own_right_to_manage_staff()
    {
        var me = await factory.CreateStaffWithRoleAsync(Permissions.StaffManage, Permissions.OrdersView); // nobody hands out what they do not hold
        var colleague = await factory.CreateStaffWithRoleAsync(Permissions.StaffManage);
        var other = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);

        async Task<T> AsMeAsync<T>(Func<IStaffAdminService, Task<T>> action)
        {
            using var scope = factory.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<StaffCaller>().UserId = me.UserId;
            return await action(scope.ServiceProvider.GetRequiredService<IStaffAdminService>());
        }

        // Neither by leaving the role that gives it, nor by taking it out of that role.
        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => AsMeAsync(s => s.SetRolesAsync(me.UserId, [other.Role])));
        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => AsMeAsync(s => s.SaveRoleAsync(new StaffRoleInput(me.Role, [Permissions.OrdersView]), me.Role)));
        Assert.Contains(Permissions.StaffManage, (await WithServiceAsync(s => s.GetRoleAsync(me.Role)))!.Permissions);

        // Someone else's roles are theirs to change, and a second role that also gives it frees the first.
        Assert.Empty((await AsMeAsync(s => s.SetRolesAsync(colleague.UserId, [])))!.Roles);
        await AsMeAsync(s => s.SetRolesAsync(me.UserId, [me.Role, colleague.Role]));
        var changed = await AsMeAsync(s => s.SaveRoleAsync(new StaffRoleInput(me.Role, [Permissions.OrdersView]), me.Role));
        Assert.DoesNotContain(Permissions.StaffManage, changed.Permissions);
        Assert.Equal([colleague.Role], (await AsMeAsync(s => s.SetRolesAsync(me.UserId, [colleague.Role])))!.Roles);
    }

    [Fact]
    public async Task A_persons_details_roles_and_state_are_changed_together()
    {
        var staff = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);
        var email = Unique("renamed") + "@test.local";

        var saved = await WithServiceAsync(s => s.UpdateStaffAsync(staff.UserId, new StaffUserUpdate($"  {email}  ", " Sam Packer ", [], false)));

        Assert.Equal(email, saved!.Email);
        Assert.Equal("Sam Packer", saved.DisplayName);
        Assert.Empty(saved.Roles);
        Assert.False(saved.Active);
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PiranhaCommerceUser>>();
        Assert.Equal(staff.UserId, (await users.FindByNameAsync(email))!.Id); // the sign-in name follows the address
        Assert.Null(await users.FindByEmailAsync(staff.Email));
    }

    [Fact]
    public async Task A_refused_change_to_a_person_saves_none_of_it()
    {
        var me = await factory.CreateStaffWithRoleAsync(Permissions.StaffManage);
        var other = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);

        async Task<StaffUserDto?> AsMeAsync(StaffUserUpdate update)
        {
            using var scope = factory.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<StaffCaller>().UserId = me.UserId;
            return await scope.ServiceProvider.GetRequiredService<IStaffAdminService>().UpdateStaffAsync(me.UserId, update);
        }

        var renamed = Unique("me") + "@test.local";
        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => AsMeAsync(new(renamed, "Me", [me.Role], false)));
        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => AsMeAsync(new(renamed, "Me", [], true)));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AsMeAsync(new(other.Email.ToUpperInvariant(), "Me", [me.Role], true)));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AsMeAsync(new("not an address", "Me", [me.Role], true)));

        var unchanged = await WithServiceAsync(s => s.GetStaffAsync(me.UserId));
        Assert.Equal(me.Email, unchanged!.Email);
        Assert.True(unchanged.Active);
        Assert.Equal([me.Role], unchanged.Roles);
    }

    [Fact]
    public async Task A_person_cannot_take_an_api_key_address_and_a_key_is_not_a_person()
    {
        var staff = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);
        var reserved = Unique("sneaky") + ApiKeyFormat.ServiceDomain;
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => WithServiceAsync(s => s.UpdateStaffAsync(staff.UserId, new StaffUserUpdate(reserved, null, [], true))));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => WithServiceAsync(s => s.CreateStaffAsync(new StaffUserInput(reserved, null, "Sneaky-Passw0rd!", []))));

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PiranhaCommerceUser>>();
        var key = new PiranhaCommerceUser { UserName = reserved, Email = reserved };
        Assert.True((await users.CreateAsync(key)).Succeeded);
        Assert.Null(await WithServiceAsync(s => s.GetStaffAsync(key.Id)));
        Assert.Null(await WithServiceAsync(s => s.UpdateStaffAsync(key.Id, new StaffUserUpdate(Unique("k") + "@test.local", null, [], true))));
    }

    [Fact]
    public async Task Managing_staff_does_not_reach_administrators()
    {
        var manager = await factory.CreateStaffWithRoleAsync(Permissions.StaffManage);
        var other = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);
        var boss = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);
        await WithServiceAsync(s => s.SetRolesAsync(boss.UserId, [PiranhaCommerceRoles.Administrator]));

        async Task RefusedAsync<TService>(Func<TService, Task> action) where TService : notnull
        {
            using var scope = factory.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<StaffCaller>().UserId = manager.UserId; // not an administrator
            await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => action(scope.ServiceProvider.GetRequiredService<TService>()));
        }

        // Nobody can be made an administrator...
        string[] admin = [PiranhaCommerceRoles.Administrator];
        await RefusedAsync<IStaffAdminService>(s => s.SetRolesAsync(other.UserId, admin));
        await RefusedAsync<IStaffAdminService>(s => s.SetRolesAsync(manager.UserId, [manager.Role, .. admin]));
        await RefusedAsync<IStaffAdminService>(s => s.UpdateStaffAsync(other.UserId, new StaffUserUpdate(other.Email, null, admin, true)));
        await RefusedAsync<IStaffAdminService>(s => s.CreateStaffAsync(new StaffUserInput(Unique("new") + "@test.local", null, "Sneaky-Passw0rd!", admin)));
        await RefusedAsync<IApiKeyService>(s => s.CreateAsync(new ApiKeyInput("Sneaky", admin)));
        // ...and an administrator cannot be changed.
        await RefusedAsync<IStaffAdminService>(s => s.SetRolesAsync(boss.UserId, []));
        await RefusedAsync<IStaffAdminService>(s => s.SetActiveAsync(boss.UserId, false));
        await RefusedAsync<IStaffAdminService>(s => s.SetPasswordAsync(boss.UserId, "Taken-over-Passw0rd!"));
        await RefusedAsync<IStaffAdminService>(s => s.UpdateStaffAsync(boss.UserId, new StaffUserUpdate(Unique("mine") + "@test.local", null, admin, true)));
        var key = await factory.Services.CreateScope().ServiceProvider.GetRequiredService<IApiKeyService>().CreateAsync(new ApiKeyInput("Theirs", admin));
        await RefusedAsync<IApiKeyService>(s => s.RevokeAsync(key.Key.Id));
        await RefusedAsync<IApiKeyService>(s => s.SetRolesAsync(key.Key.Id, []));

        var client = await factory.CreateAuthenticatedApiClientAsync(manager.Email, manager.Password);
        var limit = await client.PutAsJsonAsync($"/api/v1/staff/{boss.UserId}/locations", new { locationIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.Forbidden, limit.StatusCode);

        Assert.True((await WithServiceAsync(s => s.GetStaffAsync(boss.UserId)))!.IsAdministrator);
        await WithServiceAsync(s => s.SetRolesAsync(boss.UserId, [])); // leave no extra administrator behind for other tests
    }

    [Fact]
    public async Task Changing_a_role_changes_what_the_person_can_do_straight_away()
    {
        var staff = await factory.CreateStaffWithRoleAsync(Permissions.OrdersView);
        var client = await factory.CreateAuthenticatedApiClientAsync(staff.Email, staff.Password);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/products")).StatusCode);

        await WithServiceAsync(s => s.SaveRoleAsync(new StaffRoleInput(staff.Role, [Permissions.OrdersView, Permissions.CatalogView]), staff.Role));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/products")).StatusCode);

        await WithServiceAsync(s => s.SetActiveAsync(staff.UserId, false));
        Assert.NotEqual(HttpStatusCode.OK, (await client.GetAsync("/api/v1/products")).StatusCode);
    }

    [Fact]
    public async Task The_staff_page_is_for_people_who_manage_staff_only()
    {
        var (email, password) = await factory.CreateStaffAsync(Permissions.OrdersView);
        var browser = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var form = await (await browser.GetAsync("/admin/login")).Content.ReadAsStringAsync();
        var token = System.Text.RegularExpressions.Regex.Match(form, "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        await browser.PostAsync("/admin/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["_handler"] = "login", ["Input.Email"] = email, ["Input.Password"] = password,
        }));
        foreach (var address in new[] { "/admin/staff", "/admin/staff/roles", "/admin/staff/new", $"/admin/staff/{Guid.NewGuid()}" })
        {
            var page = await browser.GetAsync(address);
            Assert.Equal(HttpStatusCode.Redirect, page.StatusCode);
            Assert.Contains("/admin/not-allowed", page.Headers.Location!.OriginalString);
        }
    }
}
