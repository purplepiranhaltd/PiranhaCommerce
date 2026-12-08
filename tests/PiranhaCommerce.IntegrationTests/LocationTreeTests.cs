using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.IntegrationTests;

public class LocationTreeTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private async Task<T> WithAsync<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private static string Code() => "T" + Guid.NewGuid().ToString("N")[..10];

    private Task<StockLocationDto> AddAsync(Guid? parent = null, bool? holdsStock = null) =>
        WithAsync<IStockLocationService, StockLocationDto>(s => s.CreateAsync(new StockLocationInput { Code = Code(), Name = "Place " + Code(), ParentId = parent, HoldsStock = holdsStock }));

    private Task<StockLocationDto?> UpdateAsync(StockLocationDto l, Action<StockLocationInput>? change = null)
    {
        var input = new StockLocationInput { Code = l.Code, Name = l.Name, Active = l.Active };
        change?.Invoke(input);
        return WithAsync<IStockLocationService, StockLocationDto?>(s => s.UpdateAsync(l.Id, input));
    }

    private Task<StockLocationDto?> GetAsync(Guid id) => WithAsync<IStockLocationService, StockLocationDto?>(s => s.GetAsync(id));

    [Fact]
    public async Task Locations_nest_and_the_default_one_is_the_top()
    {
        var region = await AddAsync(holdsStock: false);
        var store = await AddAsync(region.Id);

        Assert.Equal(StockLocations.DefaultId, region.ParentId);
        Assert.False(region.HoldsStock);
        Assert.Equal(region.Id, store.ParentId);
        Assert.True(store.HoldsStock);
        Assert.Null((await GetAsync(StockLocations.DefaultId))!.ParentId);

        var all = await WithAsync<IStockLocationService, IReadOnlyList<StockLocationDto>>(s => s.ListAsync());
        var tree = StockLocationTree.Flatten(all);
        Assert.Equal(all.Count, tree.Count);
        Assert.Equal(StockLocations.DefaultId, tree[0].Location.Id);
        var at = tree.Select(x => x.Location.Id).ToList().IndexOf(region.Id);
        Assert.Equal((store.Id, 2), (tree[at + 1].Location.Id, tree[at + 1].Depth));
    }

    [Fact]
    public async Task An_update_that_says_nothing_about_the_tree_leaves_it_alone()
    {
        var region = await AddAsync(holdsStock: false);
        var store = await AddAsync(region.Id);

        var renamed = await UpdateAsync(store, i => i.Name = "Renamed");
        var stillGrouping = await UpdateAsync(region);

        Assert.Equal(region.Id, renamed!.ParentId);
        Assert.False(stillGrouping!.HoldsStock);
    }

    [Fact]
    public async Task The_tree_cannot_loop_and_the_top_cannot_move()
    {
        var region = await AddAsync();
        var store = await AddAsync(region.Id);

        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => UpdateAsync(region, i => i.ParentId = region.Id));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => UpdateAsync(region, i => i.ParentId = store.Id));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AddAsync(Guid.NewGuid()));
        var root = (await GetAsync(StockLocations.DefaultId))!;
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => UpdateAsync(root, i => i.ParentId = region.Id));

        Assert.Equal(StockLocations.DefaultId, (await UpdateAsync(store, i => i.ParentId = StockLocations.DefaultId))!.ParentId);
    }

    [Fact]
    public async Task Nothing_active_sits_inside_something_that_is_not()
    {
        var region = await AddAsync();
        var store = await AddAsync(region.Id);

        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => UpdateAsync(region, i => i.Active = false));
        var closed = await UpdateAsync(store, i => i.Active = false);
        var closedRegion = await UpdateAsync(region, i => i.Active = false);
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => UpdateAsync(closed!, i => i.Active = true));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AddAsync(closedRegion!.Id));
    }

    [Fact]
    public async Task Stock_only_moves_at_places_that_hold_it_and_holding_cannot_stop_while_there_is_some()
    {
        var product = await WithAsync<IProductService, ProductDto>(s => s.CreateAsync(new ProductInput { Name = "Tree thing", Sku = Code(), Price = 1m }));
        var shop = await AddAsync();
        var store = await AddAsync();
        var region = await AddAsync(holdsStock: false);

        Task<StockAdjustmentResult?> AdjustAsync(Guid location, decimal delta) =>
            WithAsync<IStockService, StockAdjustmentResult?>(s => s.AdjustAsync(product.Id, new StockAdjustmentInput { Delta = delta, Reason = "Count", LocationId = location }, "tester"));
        Task<StockTransferDto> SendAsync(Guid from, Guid to) =>
            WithAsync<IStockTransferService, StockTransferDto>(s => s.SendAsync(new StockTransferInput { FromLocationId = from, ToLocationId = to, Lines = [new() { ProductId = product.Id, Quantity = 2 }] }, new StockActor(null, "tester")));

        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => AdjustAsync(region.Id, 1));
        await AdjustAsync(shop.Id, 2);
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => SendAsync(shop.Id, region.Id));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => UpdateAsync(shop, i => i.HoldsStock = false));

        await SendAsync(shop.Id, store.Id); // the shop is now empty, but the goods are still on the way
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => UpdateAsync(shop, i => i.HoldsStock = false));
        await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => UpdateAsync(store, i => i.HoldsStock = false));
    }

    [Fact]
    public async Task The_location_online_orders_use_must_keep_holding_stock()
    {
        var root = (await GetAsync(StockLocations.DefaultId))!;
        Assert.Null(factory.Services.GetRequiredService<IOptions<EcommerceOptions>>().Value.StockLocationId);

        var refused = await Assert.ThrowsAsync<PiranhaCommerceValidationException>(() => UpdateAsync(root, i => i.HoldsStock = false));

        Assert.Contains("Online orders", string.Join(" ", refused.Errors.SelectMany(e => e.Value)));
        Assert.True((await GetAsync(StockLocations.DefaultId))!.HoldsStock);
    }
}
