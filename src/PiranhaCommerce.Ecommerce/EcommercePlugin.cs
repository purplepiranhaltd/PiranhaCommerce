using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PiranhaCommerce.Api;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Online-store behaviour layered on the shared catalogue. A future PiranhaCommerce.Epos is a sibling.</summary>
public sealed class EcommercePlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new(
        "PiranhaCommerce.Ecommerce", "Ecommerce", "0.1.0", "Online listings, baskets, checkout and orders.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new CatalogPlugin(), new CustomersPlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IModelContributor, EcommerceModelContributor>();
        services.AddSingleton<PiranhaCommerce.Core.Email.IEmailTemplateContributor, EcommerceEmailContributor>();
        services.AddScoped<IPromotionService, PromotionService>();
        services.AddScoped<IStockLocationGuard, OnlineStockLocationGuard>();
        services.AddSingleton<IOrderAllocationRule, PriorityAllocationRule>();
        services.AddSingleton<IOrderAllocationRule, StaffDecideAllocationRule>();
        services.AddSingleton<IOrderAllocationRule, NearestAllocationRule>();
        services.AddOptions<PostcodeLookupOptions>().BindConfiguration(PostcodeLookupOptions.SectionName);
        PostcodesIoLocator.Register(services);
        services.TryAddSingleton<IPostcodeLocator, PostcodesIoLocator>();
        services.AddScoped<IOnlineSupplyService, OnlineSupplyService>();
        services.AddScoped<OrderAccess>();
        services.AddSingleton<PiranhaCommerce.Core.Events.IEventTypeContributor, EcommerceEventTypes>();
        services.AddScoped<IDiscountRuleService, DiscountRuleService>();
        services.AddSingleton<IApiEndpointContributor, DiscountRuleEndpoints>();
        services.AddScoped<IVariantCreatedHandler, VariantListingHandler>();
        services.AddScoped<IProductImportExtension, ProductListingImportExtension>();
        services.AddScoped<IReportService, ReportService>();
        services.AddSingleton<IApiEndpointContributor, ReportEndpoints>();
        services.AddScoped<IVoucherService, VoucherService>();
        services.AddScoped<IGatewayService, GatewayService>();
        services.AddScoped<IUnreconciledPaymentService, UnreconciledPaymentService>();
        services.AddSingleton<IApiEndpointContributor, EcommerceApiEndpoints>();
        services.AddSingleton<IStorefrontEndpointContributor, EcommerceStorefrontEndpoints>();
        services.AddOptions<EcommerceOptions>().BindConfiguration(EcommerceOptions.SectionName);
        services.AddScoped<IProductListingService, ProductListingService>();
        // Registered as itself too: the shop's own code uses the class, so a host can wrap or replace IBasketService.
        services.AddScoped<BasketService>();
        services.AddScoped<IBasketService>(sp => sp.GetRequiredService<BasketService>());
        services.AddScoped<IGroupPricingService, GroupPricingService>();
        services.AddScoped<IPriceBreakService, PriceBreakService>();
        services.AddSingleton<IApiEndpointContributor, PriceBreakEndpoints>();
        services.AddScoped<ISaleService, SaleService>();
        services.AddSingleton<IApiEndpointContributor, SaleEndpoints>();
        services.AddSingleton<IStorefrontEndpointContributor, SaleStorefrontEndpoints>();
        services.AddScoped<IGuestBasketService>(sp => sp.GetRequiredService<BasketService>());
        services.AddSingleton<IStorefrontEndpointContributor, GuestStorefrontEndpoints>();
        services.AddSingleton<IApiEndpointContributor, GroupPricingEndpoints>();
        services.AddSingleton<IStorefrontEndpointContributor, GroupPricingStorefrontEndpoints>();
        services.AddScoped<IBasketHousekeeper, BasketHousekeeper>();
        services.AddHostedService<BasketHousekeepingService>();
        services.AddScoped<OrderMailer>();
        services.AddScoped<PiranhaCommerce.Customers.ICustomerDataContributor, EcommerceCustomerData>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IUnpaidOrderExpiry>(sp => (OrderService)sp.GetRequiredService<IOrderService>());
        services.AddHostedService<UnpaidOrderExpiryService>();
        services.AddScoped<IFulfilmentService, FulfilmentService>();
        services.AddScoped<IReturnRequestService, ReturnRequestService>();
        services.AddScoped<IDisputeService, DisputeService>();
        services.AddOptions<DisputeFileOptions>().BindConfiguration(DisputeFileOptions.SectionName);
        services.AddScoped<IShippingService, ShippingService>();
        services.AddScoped<IShippingZoneService, ShippingZoneService>();
        services.AddScoped<IShippingZoneUsage, ShippingMethodZoneUsage>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IReviewPhotoService, ReviewPhotoService>();
        services.AddSingleton<IApiEndpointContributor, ReviewPhotoEndpoints>();
        services.AddSingleton<IStorefrontEndpointContributor, ReviewPhotoStorefrontEndpoints>();
        services.AddScoped<IStockAlertService, StockAlertService>();
        services.AddScoped<IStockAlertNotifier, StockAlertNotifier>();
        services.AddHostedService<StockAlertBackgroundService>();
        services.AddScoped<ILowStockAlerter, LowStockAlerter>();
        services.AddHostedService<LowStockAlertBackgroundService>();
        services.AddSingleton<IApiEndpointContributor, StockAlertEndpoints>();
        services.AddSingleton<IStorefrontEndpointContributor, StockAlertStorefrontEndpoints>();
        services.AddScoped<PiranhaCommerce.Customers.ICustomerDataContributor, StockAlertCustomerData>();
        services.AddSingleton<IApiEndpointContributor, ReviewEndpoints>();
        services.AddSingleton<IStorefrontEndpointContributor, ReviewStorefrontEndpoints>();
        services.AddScoped<PiranhaCommerce.Customers.ICustomerDataContributor, ReviewCustomerData>();
        services.AddScoped<IShopCatalogueService, ShopCatalogueService>();
        services.AddSingleton<IStorefrontEndpointContributor, ShopCatalogueEndpoints>();
        services.AddScoped<IProductRelationService, ProductRelationService>();
        services.AddSingleton<IApiEndpointContributor, ProductRelationEndpoints>();
        services.AddSingleton<IStorefrontEndpointContributor, ProductRelationStorefrontEndpoints>();
        services.AddScoped<IWishlistService, WishlistService>();
        services.AddSingleton<IApiEndpointContributor, WishlistEndpoints>();
        services.AddSingleton<IStorefrontEndpointContributor, WishlistStorefrontEndpoints>();
        services.AddScoped<PiranhaCommerce.Customers.ICustomerDataContributor, WishlistCustomerData>();
        services.AddScoped<IShippingCarrierService, ShippingCarrierService>();
        services.AddSingleton<IApiEndpointContributor, ShippingZoneAndCarrierEndpoints>();
        services.AddScoped<ITaxClassService, TaxClassService>();
        services.AddHostedService<TaxProviderCheck>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddSingleton<IPaymentProvider, ManualPaymentProvider>();
    }
}
