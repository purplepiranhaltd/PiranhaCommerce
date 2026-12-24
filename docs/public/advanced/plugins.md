---
title: The plugin model and writing a plugin
order: 10
description: How packages plug in, and how to write your own.
---

## How plugins work

Plugins are NuGet packages referenced at build time and registered in `Program.cs`:

```csharp
builder.Services.AddPiranhaCommerceCore()
    .AddPiranhaCommerceSqlServer(connectionString)
    .AddPiranhaCommerceApi()
    .AddPiranhaCommerceAdmin()
    .AddPlugin<EcommercePlugin>()
    .AddPlugin<EcommerceAdminPlugin>()
    .AddPlugin<ManualShippingAdminPlugin>()
    .AddPlugin<ManualTaxAdminPlugin>();
```

A plugin lists the plugins it needs in `Requires` (typed instances from packages it references). They are registered
automatically, once and first, so the host above gets Catalog and Catalog.Admin without naming them.
Channel-specific product data goes in the channel's own table keyed by `ProductId` (cascade delete), and its admin UI
joins the product page through an admin slot.

There is no runtime upload or assembly scanning: only code built by the dev team runs. A plugin registers
`IModelContributor`, `IApiEndpointContributor`, `IAdminMenuContributor` and `IAdminSlotContributor` services.

## Writing a plugin

`samples/PiranhaCommerce.Example.Warranty` is a complete third-party plugin in one project, touching nothing in core. It adds a
product warranty: an entity in its own schema (`IModelContributor`), API endpoints (`IApiEndpointContributor`) and an admin panel
on the product edit page (`IAdminSlotContributor` into `AdminSlots.ProductEditPanels`). Steps for your own:

1. Implement `IPiranhaCommercePlugin`; list plugins you depend on in `Requires` (they are registered first, once).
2. Reference the plugin's package from the host and call `.AddPlugin<YourPlugin>()`.
3. **Add a migration in the host** (`dotnet ef migrations add AddYourPlugin`, once per provider). The host owns the schema, so a new
   plugin shows up as a pending model change until you do, and CI's drift check will tell you.
4. Give Razor components an explicit `@namespace` so they do not depend on the project they are compiled into.
5. **Name the permission your endpoints, pages and services need.** An endpoint, page or menu entry that names none is for administrators
   only, so a plugin that forgets is locked rather than open. Declare your own permission with an `IPermissionContributor` (the sample
   adds `warranty.edit`, which implies `catalog.view`), then use it: `RequirePermission(...)` on the endpoints,
   `[Authorize(Policy = PermissionPolicies.For("..."))]` on admin pages, `RequiredPermission:` on menu entries, and
   `[RequiresPermission("...")]` on the service-interface methods that change data. See [Staff and permissions](../guides/staff.md).

**Where your endpoints and pages live.** Everything a plugin adds to a URL goes under its own **key**: the package name without `PiranhaCommerce.`, in lower case, with each dot replaced by a dash and no dash inside a word. `PiranhaCommerce.Shipping.Manual` is `shipping-manual`; a package called `PiranhaCommerce.Shipping.RoyalMail` would be `shipping-royalmail`, not `shipping-royal-mail`.

| What | Path | Example |
|---|---|---|
| Staff and system API | `/api/v1/{key}/…` | `/api/v1/shipping-manual/methods/{id}/rates` |
| Shopper API (only if the plugin has one) | `/api/v1/storefront/{key}/…` | `/api/v1/storefront/shipping-royalmail/…` |
| Admin pages | `/admin/{key}/…` | `/admin/shipping-manual/methods/{id}/rates` |

Something that belongs to a core record still goes under your key and names the record in the path, so the warranty sample is `/api/v1/example-warranty/products/{productId}`, not under `/products`.
The packages that make up the core (Catalog, Ecommerce, Customers and the admin's own pages) keep the paths of the thing they manage, and the admin menu can place your page wherever it fits whatever its address. The `.Admin` package of a plugin shares the plugin's key: it has pages, not an API of its own.
Today this is a convention that nothing checks; see the roadmap for the check that would make the host refuse a plugin that maps outside its key.

**Where your pages go in the admin menu.** Declare a section of your own, or put an entry in one the admin provides with `ParentKey`: `reports` for reports,
and `system` for pages about running the system (Plugins, Webhooks and Audit log are there).

**Buttons on table rows.** Use `<RowButton Icon="edit" Label="Edit" OnClick="..." />` in a `<td class="actions">`, so your pages match the others. The label is the tooltip. For something that cannot be undone, use `<ConfirmRowButton Icon="trash" Label="Delete" Item="id" OnConfirm="..." />`, which asks first. The icon names are listed in `AdminIcons.cs`; an unknown name shows a dot.

Removing a plugin is also a host migration: remove the registration, then add a migration that drops its tables.

**How the code is laid out.** So that anyone can find their way round:

- **One type to a file, named after it**, records and enums included. A part of a partial class is `Type.Part.cs`. A test fails if a file declares two.
- **In a plugin package, the plugin class is at the root** (`SmtpEmailPlugin.cs`): start there to see what the package registers.
- **Larger packages group files into folders by subject** (`Shipping`, `Tax`, `Orders`), not by kind of class. Small ones stay flat.
- In the online store, catalogue, customer and SMTP email packages a folder does not change the namespace, so moving a file never breaks code that uses it.

## Writing a shipping provider

A shipping provider prices the shipping methods that name it. `src/PiranhaCommerce.Shipping.Manual` is a complete one, written to be copied; start with
`ManualShippingPlugin.cs`, whose opening comment lists the parts in the order you would write your own:

1. **Your data**, if you keep any (the manual one keeps rate rows), mapped by an `IModelContributor`. Then a host migration, as for any plugin.
2. **The provider**: implement `IShippingRateProvider` and register it with `services.AddShippingRateProvider<YourProvider>()` (it is scoped, so it can
   take the database context).
   - `Key` is stored on every method that uses it, so never change it once released. `Title` is what staff see.
   - `PriceAsync(request)` returns what the method costs for the parcel, or **null when it does not serve it** (a destination or weight it does not cover);
     the method is then left out of the options and refused at checkout. The request carries the parcel (destination, total weight, each line with its
     weight, the currency) and `GoodsValue`, the goods after discounts.
   - Return the price before tax, "free over" and free-shipping discounts: the shop applies those to every provider.
   - `SettingsPath(methodId)`, optional, is the admin page where staff set the method's prices; the Shipping methods page links to it.
3. **Setting it up**: a service with `[RequiresPermission(Permissions.SettingsManage)]` on the methods that change things, API endpoints, and an admin page in a
   separate `.Admin` package.
4. **A plugin class** that registers all of it and lists `EcommercePlugin` in `Requires`.

**Asking a carrier over the network.** `PriceAsync` runs **inside the checkout transaction**, with the basket, the stock and discount counters locked, so it must
not wait on another service. Do that in `PrepareAsync(parcel)` instead: it runs first, outside any transaction (for a quote, just before the price is asked
for), and whatever it returns arrives in `PriceAsync` as `request.Prepared`. Give your HTTP client a short timeout. If `PrepareAsync` throws, the method is treated as
not available for that parcel, so a carrier that is down never stops checkout with the other methods. `GoodsValue` is not known in `PrepareAsync`: a carrier that
charges by value should ask for its rate there and work out the value part in `PriceAsync`.

**Prepare runs in a scope of its own.** Every `PrepareAsync` call is made on an instance of your provider in its own scope (so it has its own database
context), for a quote, at checkout and for the list of shipping options, where every method's runs at the same time. `PriceAsync` is then called on a
different instance. So:

- Keep nothing on the instance between the two calls. Return everything `PriceAsync` needs from `PrepareAsync`.
- `PrepareAsync` has a time limit (`PiranhaCommerce:Ecommerce:ShippingQuoteTimeoutSeconds`, 10 by default). Pass its cancellation token to your HTTP calls.
  Past the limit the method is left out, even if your code ignores the token.

**The shop's rules come first.** Destination, weight, basket value, customer group and excluded goods are set on the method by staff and checked before
your provider is asked (see [When a method is offered](../guides/shipping.md#when-a-method-is-offered)). Your provider only needs rules of its own,
such as the carrier's own weight limit.

**Zones.** A provider that prices by shipping zone can find a destination's zone with `ShippingZoneRules.ResolveAsync`. If it stores zone ids, register an
`IShippingZoneUsage` so the zone pages count its uses, and stop a used zone being deleted (a restricting foreign key does that).

## Writing a tax provider

The shop's tax provider answers "what tax is due on these amounts". The shop works out prices, discounts, shipping and totals; the provider only taxes them. A shop has exactly one, so a new one **replaces** `PiranhaCommerce.Tax.Manual`: add yours and remove the manual one. `src/PiranhaCommerce.Tax.Manual` is a complete one, written to be copied.

1. Implement `ITaxProvider` and register it with `services.AddTaxProvider<YourProvider>()` (it is scoped). Make your plugin require `EcommercePlugin`.
2. `CalculateAsync` gets the destination, each product's line (its tax class and its amount after discounts) and the shipping amount, and returns a name, rate and amount for each. The shop rounds each to the penny and keeps them on the order, so changing your rules never changes a past order. Return null when you cannot tax the sale: it is then refused.
3. `CalculateAsync` runs **inside the checkout transaction**, so it must not call another service over the network. Do that in `PrepareAsync`, which runs first with nothing locked. `CalculateAsync` has the same time limit as `PrepareAsync` (below), and because it uses the checkout's database connection the shop cannot abandon it: **pass its cancellation token to everything you wait for.** A database error is passed on, so the checkout can be retried. What `PrepareAsync` returns is handed to `CalculateAsync`. If what is being bought changes between the two, the shop refuses the order and the buyer tries again.
4. `PrepareAsync` has a time limit (`PiranhaCommerce:Ecommerce:TaxQuoteTimeoutSeconds`, 10 by default). Pass its cancellation token to your HTTP calls. It runs in a scope of its own, as `RatesAsync` does, so the instance that prepares is not the one that calculates: hand data over in what you return, not in fields.
5. `RatesAsync` gives the rate per tax class in a country, for showing prices with tax. Leave a class out if it has no single rate.
6. Give a `SettingsPath` if you have an admin page: Orders > Tax links to it. If your settings refer to tax classes, implement `ITaxClassUsage` so a class in use is not deleted.

A provider that sends a buyer's postcode elsewhere is sending personal data: say so to your shop's users, and do not log it.
