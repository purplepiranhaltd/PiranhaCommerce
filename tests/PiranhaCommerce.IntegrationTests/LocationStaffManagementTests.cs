using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>Managing staff at a location: who is seen, what may be given, and whose account may be changed.</summary>
public class LocationStaffManagementTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private const string Password = "Passw0rd!Passw0rd";
    private static string Tag() => Guid.NewGuid().ToString("N")[..8];
    private static string Address() => $"p-{Tag()}@example.test";

    private async Task<T> WithAsync<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <summary>As the admin does it: the services know who is calling.</summary>
    private async Task<T> AsAsync<TService, T>(Guid who, Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<StaffCaller>().UserId = who;
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private Task<StockLocationDto> PlaceAsync(Guid? parent = null) =>
        WithAsync<IStockLocationService, StockLocationDto>(s => s.CreateAsync(new StockLocationInput { Code = "M" + Tag(), Name = "Place " + Tag(), ParentId = parent }));

    private async Task<string> RoleAsync(params string[] permissions) =>
        (await WithAsync<IStaffAdminService, StaffRoleDto>(s => s.SaveRoleAsync(new StaffRoleInput("Role " + Tag(), permissions)))).Name;

    private async Task<(Guid Id, string Email)> PersonAsync(IReadOnlyList<string>? businessRoles = null, StaffPlacementInput? at = null)
    {
        var email = Address();
        var created = await WithAsync<IStaffAdminService, StaffUserDto>(s => s.CreateStaffAsync(new StaffUserInput(email, null, Password, businessRoles, at)));
        return (created.Id, email);
    }

    private Task<StaffAssignmentsDto?> AssignmentsAsync(Guid who) =>
        WithAsync<IStaffLocationService, StaffAssignmentsDto?>(s => s.GetAssignmentsAsync(who));

    private sealed record Shops(StockLocationDto Norwich, StockLocationDto Cambridge, string Clerk, string Manager, Guid Boss, string BossEmail, Guid Local, Guid Away, string AwayEmail);

    // A Norwich manager, a Norwich clerk and a Cambridge clerk.
    private async Task<Shops> ShopsAsync()
    {
        var norwich = await PlaceAsync();
        var cambridge = await PlaceAsync();
        var clerk = await RoleAsync(Permissions.StockAdjust);
        var manager = await RoleAsync(Permissions.StockAdjust, Permissions.StaffManage);
        var boss = await PersonAsync(at: new(norwich.Id, [manager]));
        var local = await PersonAsync(at: new(norwich.Id, [clerk]));
        var away = await PersonAsync(at: new(cambridge.Id, [clerk]));
        return new(norwich, cambridge, clerk, manager, boss.Id, boss.Email, local.Id, away.Id, away.Email);
    }

    [Fact]
    public async Task A_locations_manager_sees_and_manages_only_the_people_there()
    {
        var s = await ShopsAsync();
        var headOffice = await PersonAsync([s.Clerk]);

        var seen = (await AsAsync<IStaffAdminService, IReadOnlyList<StaffUserDto>>(s.Boss, x => x.ListStaffAsync())).Select(u => u.Id).ToList();
        Assert.Equal(new[] { s.Boss, s.Local }.Order(), seen.Order());
        var listed = (await AsAsync<IStaffAdminService, IReadOnlyList<StaffUserDto>>(s.Boss, x => x.ListStaffAsync())).First(u => u.Id == s.Local);
        Assert.Equal($"{s.Norwich.Name}: {s.Clerk}", Assert.Single(listed.AtLocations!));
        Assert.Null(await AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.GetStaffAsync(s.Away)));
        Assert.Null(await AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.GetStaffAsync(headOffice.Id)));
        Assert.Null(await AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.SetPasswordAsync(s.Away, Password)));
        Assert.Null(await AsAsync<IStaffLocationService, StaffAssignmentsDto?>(s.Boss, x => x.GetAssignmentsAsync(s.Away)));

        // Their own people are theirs to run.
        Assert.NotNull(await AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.SetPasswordAsync(s.Local, Password)));
        Assert.False((await AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.SetActiveAsync(s.Local, false)))!.Active);

        // But not their own place in the business.
        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => AsAsync<IStaffLocationService, StaffAssignmentsDto?>(s.Boss,
            x => x.SetAssignmentsAsync(s.Boss, new(true, [new(s.Norwich.Id, [s.Manager], true)]))));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IStaffLocationService, IReadOnlyList<StaffLocationsDto>>(s.Boss, x => x.ListAsync()));

        var client = await factory.CreateAuthenticatedApiClientAsync(s.BossEmail, Password);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/staff/{s.Away}/assignments")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/staff/locations")).StatusCode);
    }

    [Fact]
    public async Task A_new_person_gets_a_role_in_the_managers_area_and_nothing_more()
    {
        var s = await ShopsAsync();
        var richer = await RoleAsync(Permissions.StockAdjust, Permissions.OrdersRefund);
        Task<StaffUserDto> AddAsync(IReadOnlyList<string>? business, StaffPlacementInput? at) =>
            AsAsync<IStaffAdminService, StaffUserDto>(s.Boss, x => x.CreateStaffAsync(new StaffUserInput(Address(), null, Password, business, at)));

        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AddAsync(null, null));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AddAsync([s.Clerk], new(s.Norwich.Id, [s.Clerk])));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AddAsync(null, new(s.Cambridge.Id, [s.Clerk])));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AddAsync(null, new(s.Norwich.Id, [richer])));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AddAsync(null, new(s.Norwich.Id, [s.Clerk], PassDown: true))); // theirs does not pass down

        var added = await AddAsync(null, new(s.Norwich.Id, [s.Clerk]));
        Assert.True(added.CanChangeAccount);
        Assert.False(added.CanChangeRoles);
    }

    [Fact]
    public async Task Someone_from_elsewhere_can_be_added_by_email_without_their_account_or_other_roles_being_touched()
    {
        var s = await ShopsAsync();
        Task<Guid> AddAsync(string email) => AsAsync<IStaffAdminService, Guid>(s.Boss, x => x.AddToLocationAsync(email, new(s.Norwich.Id, [s.Clerk])));

        Assert.Equal(s.Away, await AddAsync(s.AwayEmail.ToUpperInvariant()));
        var person = await AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.GetStaffAsync(s.Away));
        Assert.False(person!.CanChangeAccount);
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.SetPasswordAsync(s.Away, Password)));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.SetActiveAsync(s.Away, false)));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AddAsync(s.AwayEmail)); // already there

        // The Norwich manager sees only the Norwich part, and saving it leaves Cambridge alone.
        var shown = await AsAsync<IStaffLocationService, StaffAssignmentsDto?>(s.Boss, x => x.GetAssignmentsAsync(s.Away));
        Assert.Equal(s.Norwich.Id, Assert.Single(shown!.Assignments).LocationId);
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IStaffLocationService, StaffAssignmentsDto?>(s.Boss,
            x => x.SetAssignmentsAsync(s.Away, new(true, [new(s.Cambridge.Id, [s.Clerk], false)]))));
        await AsAsync<IStaffLocationService, StaffAssignmentsDto?>(s.Boss, x => x.SetAssignmentsAsync(s.Away, new(false, []))); // the cover ends
        var after = await AssignmentsAsync(s.Away);
        Assert.True(after!.BusinessRolesEverywhere);
        Assert.Equal(s.Cambridge.Id, Assert.Single(after.Assignments).LocationId);
        Assert.Null(await AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.GetStaffAsync(s.Away)));

        // Nobody who could then be taken over: switched off, no role at all, or unknown.
        var idle = await PersonAsync();
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AddAsync(idle.Email));
        await WithAsync<IStaffAdminService, StaffUserDto?>(x => x.SetActiveAsync(s.Away, false));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AddAsync(s.AwayEmail));
        var unknown = await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AddAsync(Address()));
        var admin = await factory.CreateAdministratorAsync();
        var refused = await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AddAsync(admin.Email));
        Assert.Equal(unknown.Errors["email"], refused.Errors["email"]);
    }

    [Fact]
    public async Task A_senior_role_cannot_be_given_removed_or_taken_over_by_someone_without_it()
    {
        var s = await ShopsAsync();
        var senior = await RoleAsync(Permissions.StockAdjust, Permissions.StockTransfer);
        var deputy = await PersonAsync(at: new(s.Norwich.Id, [senior]));

        Assert.False((await AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.GetStaffAsync(deputy.Id)))!.CanChangeAccount);
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IStaffAdminService, StaffUserDto?>(s.Boss, x => x.SetPasswordAsync(deputy.Id, Password)));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IStaffLocationService, StaffAssignmentsDto?>(s.Boss,
            x => x.SetAssignmentsAsync(deputy.Id, new(true, []))));
    }

    [Fact]
    public async Task Managing_staff_for_the_whole_business_survives_a_stock_limit_but_gives_only_what_is_held()
    {
        var s = await ShopsAsync();
        var hrRole = await RoleAsync(Permissions.StaffManage, Permissions.StockAdjust);
        var hr = await PersonAsync([hrRole]);
        await WithAsync<IStaffLocationService, StaffLocationsDto?>(x => x.SetAsync(hr.Id, [s.Norwich.Id])); // limited the older way, for stock

        var seen = await AsAsync<IStaffAdminService, IReadOnlyList<StaffUserDto>>(hr.Id, x => x.ListStaffAsync());
        Assert.Contains(seen, u => u.Id == s.Away);

        // Stock only at Norwich, so a stock role can be given there but not for the whole business.
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IStaffAdminService, StaffUserDto?>(hr.Id, x => x.SetRolesAsync(s.Local, [s.Clerk])));
        var richer = await RoleAsync(Permissions.OrdersRefund);
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IStaffAdminService, StaffUserDto?>(hr.Id, x => x.SetRolesAsync(hr.Id, [hrRole, richer])));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AsAsync<IStaffAdminService, StaffRoleDto>(hr.Id,
            x => x.SaveRoleAsync(new StaffRoleInput(hrRole, [Permissions.StaffManage, Permissions.StockAdjust, Permissions.OrdersRefund]), hrRole)));
    }
}
