using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>Roles given at a location, optionally passing down the tree.</summary>
public class LocationRoleTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private static string Tag() => Guid.NewGuid().ToString("N")[..8];

    private async Task<T> WithAsync<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <summary>As the admin does it: the service knows who is calling.</summary>
    private async Task<T> AsAsync<TService, T>(Guid who, Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<StaffCaller>().UserId = who;
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private Task<StockLocationDto> PlaceAsync(Guid? parent = null) =>
        WithAsync<IStockLocationService, StockLocationDto>(s => s.CreateAsync(new StockLocationInput { Code = "R" + Tag(), Name = "Place " + Tag(), ParentId = parent }));

    private Task<ProductDto> ProductAsync() =>
        WithAsync<IProductService, ProductDto>(s => s.CreateAsync(new ProductInput { Name = "Role thing " + Tag(), Sku = "R-" + Tag(), Price = 1m }));

    private async Task<string> RoleAsync(params string[] permissions) =>
        (await WithAsync<IStaffAdminService, StaffRoleDto>(s => s.SaveRoleAsync(new StaffRoleInput("Role " + Tag(), permissions)))).Name;

    /// <summary>Someone with no whole-business role.</summary>
    private async Task<(Guid Id, string Email, string Password)> PersonAsync()
    {
        var (email, password) = await factory.CreateUserWithNoRoleAsync();
        var id = await WithAsync<UserManager<PiranhaCommerceUser>, Guid>(async m => (await m.FindByEmailAsync(email))!.Id);
        return (id, email, password);
    }

    private Task<StaffAssignmentsDto?> AssignAsync(Guid who, bool everywhere, params StaffAssignmentDto[] at) =>
        WithAsync<IStaffLocationService, StaffAssignmentsDto?>(s => s.SetAssignmentsAsync(who, new StaffAssignmentsDto(everywhere, at)));

    private Task<StockAdjustmentResult?> AdjustAsync(Guid who, ProductDto product, Guid location) =>
        AsAsync<IStockService, StockAdjustmentResult?>(who, s => s.AdjustAsync(product.Id, new StockAdjustmentInput { Delta = 1, Reason = "Count", LocationId = location }, "tester"));

    [Fact]
    public async Task A_role_reaches_the_locations_inside_only_when_it_passes_down_and_follows_the_tree_as_it_changes()
    {
        var region = await PlaceAsync();
        var store = await PlaceAsync(region.Id);
        var elsewhere = await PlaceAsync();
        var product = await ProductAsync();
        var role = await RoleAsync(Permissions.StockAdjust);
        var person = await PersonAsync();

        await AssignAsync(person.Id, true, new StaffAssignmentDto(region.Id, [role], false));
        await AdjustAsync(person.Id, product, region.Id);
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AdjustAsync(person.Id, product, store.Id));

        await AssignAsync(person.Id, true, new StaffAssignmentDto(region.Id, [role], true));
        await AdjustAsync(person.Id, product, store.Id);
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AdjustAsync(person.Id, product, elsewhere.Id));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AdjustAsync(person.Id, product, StockLocations.DefaultId));

        await WithAsync<IStockLocationService, StockLocationDto?>(s => s.UpdateAsync(store.Id, new StockLocationInput { Code = store.Code, Name = store.Name, ParentId = elsewhere.Id }));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AdjustAsync(person.Id, product, store.Id));

        // Passing down from the top is everywhere.
        await AssignAsync(person.Id, true, new StaffAssignmentDto(StockLocations.DefaultId, [role], true));
        await AdjustAsync(person.Id, product, store.Id);
        await AdjustAsync(person.Id, product, StockLocations.DefaultId);
    }

    [Fact]
    public async Task Over_the_API_a_location_role_gives_stock_work_there_and_nothing_else_it_holds()
    {
        var shop = await PlaceAsync();
        var other = await PlaceAsync();
        var product = await ProductAsync();
        var role = await RoleAsync(Permissions.StockAdjust, Permissions.CustomersView);
        var person = await PersonAsync();
        await AssignAsync(person.Id, true, new StaffAssignmentDto(shop.Id, [role], false));
        var client = await factory.CreateAuthenticatedApiClientAsync(person.Email, person.Password);

        Task<HttpResponseMessage> Adjust(Guid location) => client.PostAsJsonAsync($"/api/v1/products/{product.Id}/stock/adjustments", new StockAdjustmentInput { Delta = 1, LocationId = location, Reason = "x" });

        Assert.Equal(HttpStatusCode.OK, (await Adjust(shop.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Adjust(other.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/products/{product.Id}")).StatusCode); // implied by adjusting stock
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/customers")).StatusCode);        // listed, but not implied
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/stock-locations", new StockLocationInput { Code = "N" + Tag(), Name = "New" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/v1/stock-locations/{other.Id}", new StockLocationInput { Code = other.Code, Name = other.Name, ParentId = shop.Id })).StatusCode);
    }

    [Fact]
    public async Task Whole_business_roles_stop_giving_stock_rights_everywhere_when_that_is_switched_off()
    {
        var shop = await PlaceAsync();
        var product = await ProductAsync();
        var staff = await factory.CreateStaffWithRoleAsync(Permissions.StockAdjust, Permissions.CustomersView);
        await AdjustAsync(staff.UserId, product, shop.Id);

        await AssignAsync(staff.UserId, false, new StaffAssignmentDto(shop.Id, [staff.Role], false));
        await AdjustAsync(staff.UserId, product, shop.Id);
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() => AdjustAsync(staff.UserId, product, StockLocations.DefaultId));
        var client = await factory.CreateAuthenticatedApiClientAsync(staff.Email, staff.Password);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/customers")).StatusCode);

        // An import writes stock at the default location, so its stock column is refused too.
        var csv = new MemoryStream(Encoding.UTF8.GetBytes("name,sku,price,stock\nImported,I-" + Tag() + ",1,5\n"));
        await Assert.ThrowsAsync<PiranhaCommerceForbiddenException>(() =>
            AsAsync<ICatalogTransferService, ProductImportResultDto>(staff.UserId, s => s.ImportProductsAsync(csv, new ProductImportRequest())));
    }

    [Fact]
    public async Task Administrator_stays_whole_business_and_a_role_in_use_at_a_location_cannot_be_deleted()
    {
        var shop = await PlaceAsync();
        var role = await RoleAsync(Permissions.StockAdjust);
        var person = await PersonAsync();
        var admin = await factory.CreateAdministratorAsync();

        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AssignAsync(person.Id, true, new StaffAssignmentDto(shop.Id, [PiranhaCommerceRoles.Administrator], true)));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AssignAsync(admin.Id, false));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AssignAsync(person.Id, true, new StaffAssignmentDto(shop.Id, [], false)));

        await AssignAsync(person.Id, true, new StaffAssignmentDto(shop.Id, [role], false));
        await Assert.ThrowsAsync<PiranhaCommerceConflictException>(() => WithAsync<IStaffAdminService, bool>(s => s.DeleteRoleAsync(role)));
        await AssignAsync(person.Id, true);
        Assert.True(await WithAsync<IStaffAdminService, bool>(s => s.DeleteRoleAsync(role)));
    }
}