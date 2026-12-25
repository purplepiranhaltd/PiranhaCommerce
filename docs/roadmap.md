# Roadmap and open design notes

Things we have agreed need doing but have not built. Each entry records the requirement as stated, so the design starts from it.
What is already built is described in the documentation (`docs/public`).

## Gaps compared with nopCommerce (the order we plan to close them)

Compared against nopCommerce 4.90 (released October 2025) on 24 November 2026; the roadmap's own entries were checked against the code on 1 December 2026 (four stale lines corrected), and again in part on 8 December 2026.
The nopCommerce side comes from its public feature pages and release write-ups (several from third parties), not from running it, so treat the detail as indicative.

**nopCommerce 5.00 (not yet compared in full).** GitHub's releases page shows 5.00.0 (27 October) and 5.00.1 (9 November, bug fixes only, "Latest"), and the 5.00.0 page says it needs
.NET 10 (the year is not shown on GitHub; the dates are 2026 by other sources). That is all confirmed first-hand. nopCommerce's own release-notes, "what's new" and documentation pages refused automated
access (HTTP 403) on 1 December 2026, and GitHub's release pages point to them without listing changes, so the 5.00 feature list has not been read from an official source. What search results
report from nopCommerce's 5.00 announcement and from third-party summaries, to be checked in a browser before relying on it, and where we stand:

- Price lists (named lists of prices): open. We have group prices by percentage, category percentage and fixed price, not separate price lists.
- Choosing a delivery date at checkout: open (delivery dates are already on the shipping gap list).
- Consolidated or split orders per vendor: needs vendors (item 10), open.
- A reminders module for abandoned carts, pending registrations and pending orders: open. We clear old baskets and cancel unpaid orders, but send no reminders. The email outbox they would send through is built.
- Signing in with a phone number and an SMS code: open.
- The EU "withdrawal button" (Directive (EU) 2023/2673) and product-safety information: open, and a compliance matter for shops selling to EU consumers, so worth checking early.
- cXML PunchOut (B2B procurement systems), AI recommendations and a chatbot, a product feed for ChatGPT shopping, and 3D product models: open, and mostly outside what a headless engine needs.

PiranhaCommerce is headless: an API and an admin, with a sample shop front but no themes or CMS, so storefront and CMS features are out of scope by design. The two differ in kind: nopCommerce is a finished shop you configure, PiranhaCommerce is the commerce
engine you build a shop on. Order of work, each marked built or open:

1. **Product options and variants: built**, with pictures per variant. Open: a price as an adjustment to the parent, renaming values.
2. **Product images and media, with SEO fields: built**: a file store plugin point (local disk, Azure Blob), pictures with sizes made by an imaging package (SkiaSharp), slugs and page text.
   Open: slug history and redirects, bulk upload and video.
3. **Catalogue import and export: built**, as CSV with variants, categories, barcodes, stock and the online listing, checked before anything is saved.
   Open: Excel files, stock at other locations, group prices, pictures by address, and large files imported in the background.
4. **Reports and the audit log: built.** Reports (API `/reports/sales|products|categories|customers|tax`, `GET /stock/low`; admin Reports > Orders and Reports > Low stock) cover sales by day, week or month,
   best sellers (optionally variants under their parent), sales by category, top customers, tax by rate and low stock, each as JSON or CSV. Orders that were not cancelled count on the day placed (UTC).
   The audit log (package `PiranhaCommerce.Audit`, admin page Audit log) records who created, changed or deleted catalogue, price, promotion, tax, shipping, customer-group, customer and order records. Open: profit (no cost price held), reports by sales channel, charts, and for the log: entries for other record types, history panels on the product and order pages, and keeping it to a set number of days.
5. **Quantity breaks and minimum or maximum order quantities: built**. **The discount engine: built** (automatic discounts, free-shipping codes, discounts on chosen products or categories, buy-X-get-Y, per-customer limits, stacking).
   Open for discounts: a discount on the order total (not goods), tiered spend thresholds, "spend X get a free gift", and gift-with-purchase products. Open for breaks: a variant does not inherit its parent's breaks, breaks cannot be set by catalogue import, quantity steps (multiples of 6) and
   limits per customer.
6. **Outbound webhooks: built** (order placed and stage changed, payment received and refunded, shipment, return, dispute opened and closed). Open for webhooks: events for product,
   customer and stock changes, a per-endpoint rate limit, and blocking addresses that resolve to private networks.
7. **Shipping zones and carriers:** built (zones by country and postcode area, rates by zone, carriers with tracking links). **Shipping providers: built**: a plug-in point
   (`IShippingRateProvider`, with a `PrepareAsync` step outside the checkout transaction for carriers), and the manual rates moved into their own package
   (`PiranhaCommerce.Shipping.Manual`), now by destination, weight and basket value, with a fixed amount, a percentage of the basket and a charge per kg.
   **Shipping method rules: built**: several methods and carriers at once, each method offered only to chosen countries or zones, by parcel weight, by basket
   value, to a customer group, and not with chosen products or categories; methods sharing an option group show as the cheapest; carriers asked in parallel
   with a time limit. Limiting a method by the sending location (click and collect), rates by item count, labels, pick-up in store and delivery dates: open.
   **Later: the real carriers.** Live rates and labels for the carriers the shop actually uses (Royal Mail, DPD, Evri, Parcelforce, ShipStation and so on): needs the owner's carrier accounts and
   a choice of which first. Never call a carrier from inside the checkout transaction; fetch rates before it and keep the chosen price on the quote.
8. **Multi-currency and translations:** open, heaviest design work (see the Translations section).
9. **Reviews, back-in-stock requests, wishlists and related/cross-sell products: built**. **Brands: built** (with filter counts on the listing). **Specification attributes: built** (including the CSV import and export). **Staff low-stock alerts: built** (one digest to `AlertEmail`, once per dip). **Review replies from the shop: built** (the reviewer is emailed the first time). **Tags: built** (browse by link, searchable, in the CSV). **Review photos: built** (re-made to strip location data, hidden until approved). **"Was this helpful" votes: built.** Nothing open from this item.
10. **Multi-store and vendors:** open, only if a use case needs them.

Also open from the comparison, with where each stands:

- **Payments:** other gateways (PayPal, Adyen and others). Stripe, gift vouchers, refunds, disputes and reconciliation are built.
- **Shipping:** live carrier rates and labels (item 7). Zones, manual rates (by weight and basket value), the carrier plug-in point and tracking links are built.
- **Currency and language:** multi-currency and translations (item 8).
- **Accounts:** reward points, customer-defined attributes. Finer staff permissions and API keys for integrations are built (see the staff guide).
- **Marketing and content:** a newsletter list (nopCommerce 4.90 has several), multiple wishlists per shopper, request-a-quote, and AI help with product text. Blogs, news, polls, forums and themes are out of scope.
- **Databases:** a MySQL package (and MariaDB if it comes free), alongside SQL Server, Azure SQL and PostgreSQL. Planned as one more provider package, like `PiranhaCommerce.Data.PostgreSql`: `PiranhaCommerce.Data.MySql` with an `AddPiranhaCommerceMySql()`
  registration, a host-owned migration set in its own project (as `PiranhaCommerce.Web.Migrations.PostgreSql` is), and a CI job that runs the whole integration suite against MySQL.
  To settle first: which EF Core provider to use (the Oracle one or Pomelo) and whether it supports the EF Core version we are on; the minimum MySQL version; and the collation, since the suite
  already catches providers that sort or compare text differently (PostgreSQL sorts case-sensitively; our sorts are done in code for that reason). Also check decimal precision for money,
  `DateTimeOffset` handling, and any cascade or index rules that differ. Done when the full suite passes on MySQL in CI and the docs list it as supported.
- **Analytics plugins** (the sample shop and promo site only add the plain Plausible script to pages today):
  - `PiranhaCommerce.Analytics.Plausible`: full ecommerce tracking, not only page views. Product views, add to basket, each checkout step and purchases with revenue (Plausible custom events and
    revenue goals), and refunds if Plausible can express them. Settings for the site domain and script host, off when the domain is blank. Purchases should be reported from the server (Plausible's
    Events API) so they are not lost when the shopper does not return from the payment gateway. It must keep the rule the sample follows: no tokens, email addresses or other personal data in a
    reported address or event (`ShopAnalytics`).
  - `PiranhaCommerce.Analytics.GoogleAnalytics`: a good idea alongside it. GA4's ecommerce events (and the Measurement Protocol for server-side purchases). Unlike Plausible it uses cookies, so it
    needs the shopper's consent first: the plugin has to work with a consent banner (Consent Mode) and send nothing without consent.
  - Design the ecommerce events once, as one contract both plugins (and any other) listen to.
- **Operations:** a general message queue (email through the outbox, and webhooks, already retry on their own), a scheduled task view, search-engine integration (Elasticsearch and the like), and a shared (Redis) rate limiter.
- **Selling through others:** multi-store and vendors who sign in to manage their own products and orders (item 10).
- **Ecosystem and accessibility:** nopCommerce has fifteen-plus years in production, a plugin and theme marketplace and a partner network, and 4.90 added accessibility changes for the European Accessibility Act. PiranhaCommerce has none of these. An accessibility pass on the admin and the sample shop was done on 1 December 2026 (see the sample shop guide): automated checks are clean, but it is not an audit against the European Accessibility Act, and nobody has yet used it with a screen reader.

Where PiranhaCommerce is ahead or different: weighed and fractional stock, locations and transfers with a ledger, low-stock alerts, payment reconciliation and disputes, shopper and staff
privacy tools (export and erasure), reviews with photos, shop replies and helpful votes, an API for everything with signed webhooks and an audit log, specifications with filter
counts, and plugins as NuGet packages (host-owned migrations) rather than uploaded DLLs. PiranhaCommerce is source-available under an attribution licence, with a paid Commercial Licence that removes the notice; nopCommerce does much the same with its own licence.

## Code to review by hand

Asked for on 24 December 2026, after the files were split one type to each: some code is hard to follow however it is filed. Review these by hand and decide what to break up.
Sizes are in lines, as measured that day.

Worth looking at first, because they decide things:

- [ ] `Ecommerce/Orders/OrderService.cs` (640): `CheckoutAsync` is one method of about 300 lines, and `ChangeStageCoreAsync` about 150.
- [ ] `Ecommerce.Admin/Pages/OrderDetail.razor` (790): the whole order page, markup and code together.
- [ ] `Ecommerce/Fulfilment/FulfilmentService.cs` (440): `RecordReturnAsync` (130) and `ShipAsync` (100).
- [ ] `Catalog/ImportExport/CatalogTransferService.cs` (530): import and export in one class.
- [ ] `samples/PiranhaCommerce.Web/Shop/ShopForms.cs` (490): `MapAccount` is about 200 lines, in the code others copy.
- [ ] `Core/Identity/StaffAdminService.cs` (440) and `Payments.Stripe/StripeGateway.cs` (320).

Long, but mostly one entry after another, so less urgent:

- [ ] `OnModelCreating` in the model contributors (Ecommerce 490, Catalog 260, Customers 110): could be one configuration class for each entity.
- [ ] `MapEndpoints` in `Ecommerce/EcommerceApiEndpoints.cs` (310) and `Customers/CustomerStorefrontEndpoints.cs` (180).
- [ ] `GetTemplates` in `Ecommerce/Orders/EcommerceEmailContributor.cs` (140).

## US English in code: to review

Decided 25 December 2026: **code is in US English; the content on the sample shop is in UK English** (admin text and documentation stay UK English, as
[vocabulary.md](vocabulary.md) says). Not all the code follows this yet. Review it and sort it out later.

Found so far, not a full audit:

- [ ] `Fulfilment` and `fulfil`: the service, its types, the folder and a migration's name (US `Fulfillment`, `Fulfill`).
- [ ] `ShopCatalogue...` types and the sample's `SampleCatalogue` (`Catalog`).
- [ ] `Cancelled`, in an order stage, `CancelledUtc`, `CancelledBy` and method names (`Canceled`; `CancellationToken` is already right).
- [ ] Odd ones: `Colours`, `Summarise`, `Normalise`, `Customised`, `Anonymise`.
- [ ] The permission keys `orders.fulfil` and `orders.fulfil.everywhere`.
- [ ] Names in [vocabulary.md](vocabulary.md) that the code does not use, such as `VariantAxis` (the code has `ProductOption`).

Some of these are breaking changes: public types, values the API returns, database columns (which need a migration) and permission keys already saved
against roles (which need their data moving). Cheapest while still alpha.

## Namespaces should follow folders: to review and correct

Decided 25 December 2026: **every namespace follows its folder.** On that day 614 of 1,088 C# files did not, nearly all because files were grouped into
folders with their namespaces left alone:

- [ ] `Ecommerce`: 392 files (all its subject folders).
- [ ] `Catalog`: 145 files (all its subject folders).
- [ ] `Customers`: 60 files (`Accounts`, `Groups`).
- [ ] `Email.Smtp`: 16 files (`Templates`).
- [ ] `Api`: 1 file (in `Auth`).
- [ ] Afterwards: have `CodeLayoutTests` check it, and reword "How the code is laid out" in the plugins guide.

Things to plan for:

- It is a breaking change: public types in published packages move, so anyone using them must change their `using` lines. Cheapest while still alpha.
  Doing the US English renames above at the same time would break them once, not twice.
- Hosts need a new migration, because EF's snapshot records entity classes by their full names. Expected to change no tables; check that.
- New namespaces such as `PiranhaCommerce.Ecommerce.Tax`, `.Shipping` and `.Payments` share a name with the separate packages
  `PiranhaCommerce.Tax.*`, `.Shipping.*` and `.Payments.*`. Inside `Ecommerce` the short form then means the folder, so watch for names that stop resolving.

## Licence: open source or source-available, to revisit

Raised 25 December 2026. PiranhaCommerce is described as source-available because its licence is its own and not one the Open Source Initiative (OSI)
has approved. Revisit whether to move to an OSI-approved licence.

- Options to weigh: stay as now; AGPL v3 with an attribution term, plus a commercial licence; CPAL; MIT or Apache (which would give up charging to
  remove the notice).
- The trade: the approved licences that keep a required notice also require people to share their changes, which the current licence does not.
- Versions already published stay under the licence they were published with.
- Either way, reword the licensing page: it gives the attribution condition as the reason this is not open source, which is too simple, since at least
  one approved licence (CPAL) also requires visible attribution.

## A test project for each package

Asked for on 25 December 2026: each package, core and plugin alike, should have its own test project, for example `PiranhaCommerce.Email.Mailjet.Tests` or
`PiranhaCommerce.Catalog.Tests`. It separates concerns, lets a package be tested on its own, makes its tests easy to find and gives community authors an
example to copy. Today nearly all of them are mixed into `PiranhaCommerce.IntegrationTests`.

Proposed, to be agreed before building:

- One test project for each package, holding both its unit tests and its integration tests. An `.Admin` package has a test project of its own
  (for example `PiranhaCommerce.Email.Smtp.Admin.Tests`), because it is easier to read, even where it holds little.
- `PiranhaCommerce.IntegrationTests` stays only for behaviour that spans packages (checkout with tax and shipping, the sample shop). A core package's
  plugin points are tested in that package's project.
- A package is tested with only the packages it requires installed, so that a hidden dependency on another one shows up.
- First, a shared testing package (say `PiranhaCommerce.Testing`): a small host with the core and the plugins under test, a throwaway database, sign-in
  helpers and stand-ins. Publishing it would let authors outside this repository test their plugins the same way. Today's test host boots the whole sample app.
- To settle: hosts own migrations, so a small test host would create its database from the model. Check that this gives everything a plugin needs, and keep
  testing the real migrations in the integration tests.
- Then move one plugin as the pattern (Mailjet), and one core package (Catalog), before the rest.
- While doing it: the Azure Blob tests should report as skipped, not passed, when there is no emulator, and Skia imaging needs tests of its own.
- Group the test projects into solution folders (for example `tests/core` and `tests/plugins`), so that thirty or so projects do not sit in one flat list.

## Source projects grouped the same way, to consider

Raised on 25 December 2026. `src` holds 31 projects side by side. We may want to group them as the tests will be grouped, say `core` and `plugins`, so that a
package and its tests are found in matching places.

- Solution folders alone change what an editor shows and nothing else. Moving the directories on disk also changes project references, the solution file,
  paths written in the documentation, and any script that expects the packages directly under `src`.
- Grouping folders above a project do not change its namespaces: those follow the folders inside the project.
- To settle: which packages count as core (the data providers, for instance).
- Best done with the test projects, so that paths are only rearranged once.

## Integration tests grouped by subject

Asked for on 25 December 2026. About a hundred files sit in one folder. After the plugins' tests have moved out, group the rest into folders by subject, with
namespaces following the folders.

## Admin dashboard

The dashboard should be useful: figures such as orders, registered customers and low-stock products, as nopCommerce shows. Not yet started. The list of
installed plugins has moved to System > Plugins, and packages can already add to the dashboard through the `dashboard.top` and `dashboard.bottom` slots.

## Locations, roles per location and fulfilment

Agreed December 2026, built in stages.

1. **Location tree** (built): locations inside one another under the default one, each holding stock or only grouping others.
2. **Roles per location** (built): each assignment is a person, a location, one or more roles, and optionally everything below. Existing roles
   became whole-business roles. Someone who manages staff at a location (and below, when passed down) sees only the people there, can bring in
   others by email address, gives only roles whose permissions they hold
   there, and changes an account only when all its assignments are inside their area. Editing roles needs it on the top location.
3. **Several supplying locations** (built): a business ticks which locations supply online orders. An order is allocated when placed and may be
   split into shipments. The rule is replaceable, with two built in: priority order (fewest locations, highest ranked first) and staff decide,
   which sets stock aside by priority and waits for staff to confirm or move it. Unsent stock can be moved under either.
4. **Orders follow the stock** (built): `orders.view` and `orders.fulfil` are given per location. Someone with them at a location sees the orders
   it supplies and sends, takes back and moves only its items. Refunding, cancelling a whole order, taking payments and the wider order pages need
   the permission for the whole business. Reports by location come later.
5. **Nearest to the customer** (built): a third rule. Locations have a UK postcode; the rule looks up the buyer's and the locations' postcodes through a
   replaceable `IPostcodeLocator` (postcodes.io first, UK only, postcodes kept in memory) and, between equal choices, picks the nearest. Fewest
   locations still comes first. Without a usable postcode it is priority order.

## Stock transfers and staff locations

Built: a transfer is sent by one person and received by another, in transit between, with every step in the stock ledger; a
difference between sent and received is recorded and flagged; a staff user can be limited to certain locations.

How the open questions were settled, so they can be revisited:

- **Assignment, not sign-in.** A staff user is assigned to zero or more locations (`PUT /staff/{userId}/locations`). Zero means not limited (this keeps
  every existing user working). The location an action happens at is named on the action (send from X, receive at Y, adjust at Z) and checked against
  the assignment, so a person who works at two sites needs no "choose a location" step at sign-in.
- **Per location:** sending, receiving, cancelling and manual stock adjustments. Everything else (catalogue, reports, orders) is global.
- **Two people:** the receiver must be a different user from the sender, unless `PiranhaCommerce:Stock:AllowSameUserToReceive` is set for a one-person shop.

Not built:

- Signing in *at* a location (a location claim in the token) and a till that implies one: this is for EPOS, which can add it on top of the assignment.
- Receiving a transfer in parts over several visits, and a write-off record for the difference (today the difference is on the transfer, not on a shelf).
- Transfers raised by the receiving site as a request, and approval before stock leaves.

## Pricing: what is left

Built: sales, and group prices, by group percentage, by category percentage and by fixed price per product. Where each part stands:

- **Sale and offer prices:** built: dated sales by percentage or fixed price on all products, categories or named products, for everyone. Not built:
  a sale for one customer group only, and recurring sales (copy a sale to run it again). (Buy-X-get-Y offers are built, as discounts: item 5.)
- **Advertised member prices** (like a supermarket's loyalty-card price): show everyone the member price, but only members get it. Today a shopper
  only sees a different price once they are identified, because the price lookup is by customer. This needs the member price returned alongside the
  regular price for people who are not members, and wording to say who qualifies.
- **Tax-inclusive display:** built for showing: price lookups and quotes return tax-inclusive figures for a destination. Still open: entering prices
  tax-inclusive (see Tax below), and a way for a shop front to show tax-inclusive figures on a basket before a destination is chosen without calling the quote.
- **Minimum quantities and quantity breaks** ("10 or more at X"): built (see item 5).

## Translations (on hold, needs design)

Deliberately not started: it needs a lot of thought. It covers the admin and the storefront. User-facing text is kept out of the data model so far, so that adding it
should need no migrations per language.

**Multi-language support includes UK and US English for the admin** (raised 25 December 2026). Until it is built, the admin is written in UK English.

Questions to settle first:

- What is translated, and in what order: catalogue text (product, category and shipping method names and descriptions), emails, admin screens, API messages
  (these would first need stable error codes so clients can translate by code).
- Languages: a fixed list in configuration or added by staff; fallback to the default language or hide; one language per language or regional variants.
- Storage: a translations table keyed by item, field and language (no migration per language) or columns per language.
- Who sees which: language from `Accept-Language` or a parameter; a shopper's saved language for emails; the language an order was placed in.
- Entering translations: sections on each admin page, bulk import and export, a report of untranslated items, and whether any machine suggestions.
- Related: translated URL slugs, selling in other currencies and countries, tax-inclusive display.

## Customer groups and negative stock: what is left

- Customer groups: built (named sets of customers, promotions limited to a group, group prices). Group-limited shipping methods are built. Not built: price lists,
  automatic membership rules, and group-limited payment methods.
- Alerts and recount tasks for negative stock (the report and per-movement balances exist).

## Plugin addresses: make the host enforce them

The convention is written down (see "Where your endpoints and pages live" in the plugins guide): a plugin's staff API is `/api/v1/{key}/…`, its shopper API `/api/v1/storefront/{key}/…` and its admin pages `/admin/{key}/…`,
where the key is the package name without `PiranhaCommerce.`, lower case, dots as dashes and no dash inside a word. Nothing checks it yet: an `IApiEndpointContributor` is handed the whole `/api/v1` group and can map any path, so two plugins can clash
(the clash only shows as an error on that route at run time) and a plugin can sit inside a core path.

To do: give each plugin an endpoint group already mounted at its key (so it cannot map outside it), make the key part of `PluginInfo` and refuse to start when two plugins share one, and refuse an admin page route outside `/admin/{key}`.
The core packages are exempt. Moving a plugin onto the group is a breaking change to its routes, so do it with the key rule for the packages we ship (`Shipping.Manual` and the warranty sample already follow it by hand).

## Shipping: to revisit

Shipping is built (see the shipping guide), but we agreed to come back to how it is framed. Points raised on 12 December 2026:

- **Fulfilment methods instead of shipping methods?** A method today means "a way to get the goods to the buyer, priced by a provider". Collecting in a shop, a courier, and a download are all ways to fulfil an order,
  and a basket may need more than one. Decide whether the thing a buyer chooses should be called a fulfilment method, and what that does to the names in the admin, the API (`/configuration/shipping-methods` and the rest), the plugin
  interface (`IShippingRateProvider`) and the packages (`Shipping.Manual`).
- **Digital goods** such as music, video and software. They have no parcel, weight or address, so they need no shipping method and the checkout should not ask for one. Open questions: how a product says it is digital; what the buyer receives
  and when (a download link on the order, an emailed key, access that expires, a limit on downloads); where the files are kept (the file store plugin point is the likely home) and how they are protected from sharing; what refunds and returns
  mean for something already delivered; tax (digital goods are taxed by the buyer's country in some places); and an order that mixes digital and physical lines, which would ship in part and deliver in part.
- Click and collect (the buyer picks the store first, so the location is known) and the other "Not built" shipping items are listed in the shipping guide and belong in the same review.

## Tax and sign-in as swappable plugins

Requirement as stated: tax and sign-in providers should be built as plugins and be swappable, the way shipping providers and payment providers are.

Where things stand (checked 12 December 2026):

- **Tax: built** (17 December 2026). `ITaxProvider` is the plugin point and `PiranhaCommerce.Tax.Manual` the default and worked example; a shop has exactly one, chosen by which package
  the host adds. Not built: choosing between installed providers in the admin, a package for an outside service (Avalara, TaxJar), and passing the buyer's full address (only country and postcode are given).
- **Sign-in** is split. Shopper social sign-in is already its own package (`Customers.SocialSignIn`), and its providers are settings (any OpenID Connect provider),
  but there is no interface for a different kind of provider. Staff and shopper sign-in with a password, two-factor and API keys are in Core and the Api package, and cannot be replaced.

To do, in the order that follows the shipping provider design (a small interface, one key per provider, settings pages owned by the plugin, a package written to be copied):

1. A sign-in provider interface, so passkeys, SAML or OpenID Connect single sign-on for staff, or an SMS code, can be added as packages. Decide what stays fixed in Core
   (the account, lockout, rate limiting and two-factor rules), and make sure a provider cannot weaken them.
2. Admin pages to choose the provider, as for shipping methods, and a docs section each for writing one.

## Security hardening

- Built: rate limiting on `POST /api/v1/auth/token` and the admin sign-in POST (10 a minute per client address, IPv6 by /64).
  Still open: limits are per host process, so several instances each allow their own count (a shared store such as Redis would fix
  that); a slow attack spread over many addresses is not stopped by either lockout or this; and the limit is only as accurate as
  the host's forwarded-headers setup.

## Tax: what is left

Built: tax classes (a default "Standard", plus any you add), a rate per class per destination country, tax per order line copied onto
the line, shipping taxed at the default class's rate, a per-rate summary on quotes and orders.

Not built:

- A region (state or province) within a country, for places that tax by region.
- Choosing the rate postage is taxed at: it is always the default class's. Some countries tax postage at the goods' rate, or at the
  highest rate in the basket.
- Tax-inclusive pricing (prices entered with tax included), since many shops show prices that way.
- Several taxes stacked on one line (for example federal plus provincial) and exemptions (tax-exempt customers or goods).
- Rate changes on a date (for example a VAT change at midnight): today a rule's rate is simply edited.
- A product's tax class lives on its **online listing** (Ecommerce), so a till would not see it. When the EPOS arrives, the class
  and rules probably move to Catalog or a small shared tax module.
- The default-class switch is one transaction, but two simultaneous switches could leave two defaults; the lowest id wins until fixed.

## Shopper accounts: what is left

Built: register, sign in (own table, own token audience and key), profile, address book, password change, baskets and checkout owned
by the shopper, order history, claim an anonymous basket.

Where the rest stands:

- **Email**: the plugin point (`IEmailSender`), password reset / first sign-in by emailed link, and order confirmations and order updates (sent, cancelled, refunded) are built.
  SMTP sender is built, with editable templates in its own admin section. A Mailjet package is built (`PiranhaCommerce.Email.Mailjet`: words live in Mailjet; a message is a key plus variables), tested against a stand-in, not yet a live account. HTML and editable templates are built in the SMTP package. A stored, retried outbox is built (`PiranhaCommerce.Email.Outbox`). Not built: other providers (SendGrid, Azure Communication Services - a plugin each),
  and a welcome email. Failed emails are listed with a Send again button (Email > Failed emails). A verified email before sign-in is built as an option (`RequireVerifiedEmail`, off by default).
- Staff admin for shopper accounts and ending sessions early are built (a session version on each sign-in, checked on every call).
  Staff actions on a sign-in are recorded (who, what, when). Refresh tokens are built (single use, rotated, revoked on reuse). Shoppers can list their devices, end one and sign out everywhere.
- Guest order lookup (an order placed as a guest can only be seen from the checkout response and the confirmation email), and offering a guest to turn their order into an account.
- Customer data export and erasure are built for staff (orders anonymised, never deleted). Shoppers can export and erase their own account through the storefront API.
  Not built: a scheduled retention clean-up, and erasure in the payment provider and email provider.
- Social sign-in is built as an optional package. The sample shop has a Google button. Not built: buttons for other providers, Facebook (it does not give an ID token to verify).
- Shopper sign-in is rate limited by client address (with the staff limits) but there is no CAPTCHA or breached-password check.

## Baskets and orders: decisions and what is left

Decided: baskets and orders sit behind the existing API authorisation (read policy to read, write policy to change). There is no
shopper identity in this API, so a storefront backend calls with its own token and keeps the unguessable basket id for the shopper.
Signed-in shoppers also have their own `/storefront` endpoints (below), where baskets are owned by the customer.

Built: basket (lines, live prices, published products only); checkout in one transaction (order, numbered copy of names/prices/addresses,
stock taken from the shelf); order stages Placed, Processing, Completed, Cancelled (cancelling returns stock once); admin order pages.

Where the rest stands:

- Promotions: the discount engine is built (see item 5): codes, automatic discounts, free-shipping codes, discounts on chosen products or categories,
  buy-X-get-Y, per-customer limits and stacking. Not built: a discount on the order total, spending tiers, free gifts, and refunds that adjust a discount after a partial return.
- Gift vouchers are built (issue, pay at checkout, return on cancel or in part by staff, ledger). Not built: selling a voucher as a product (an order line
  that issues one on payment), voucher use from the shopper side ("check my balance"), expiry
  reminders, and a per-code attempt limit beyond the shared request limiter.
- Payment gateways: the plugin point is built (start a payment, signed webhooks, idempotent recording; tested with a fake gateway).
  Stripe is built (`PiranhaCommerce.Payments.Stripe`). Unreconciled payments are listed in the admin (retry or resolve with a note).
  An email alert goes to `AlertEmail` when something lands on that list. Disputes and failed refunds are recorded and alerted. Dispute evidence files are built. Not built: a shopper-facing "payment pending" state, and payment on delayed methods that confirm days later.
- Shipping: methods priced by a replaceable provider; the manual one charges one price, or by destination, weight and basket value (optionally free above a spend).
  Rules on each method (destination, weight, value, customer group, excluded goods) decide when it is offered, whatever the provider.
  Zones (countries or postcode areas) and carriers with tracking links are built. Not built: rates by item count, dimensional weight, live rates and labels.
- Tax: classes and per-country rates are built, prices are entered tax-exclusive; see "Tax: what is left" above.
- Fulfilment: parcels, tracking, partial shipment, returns (with a restock choice per line) and refunds through the provider are built. Not built:
  return labels, exchanges, automatic expiry of unanswered return requests,
  and correcting the order automatically when a provider refund later fails (it is listed as unreconciled and alerted, for staff to deal with).
- Stock is taken when the order is placed (checkout is one step, so there is no separate hold). An order nobody pays no longer holds it for ever: with
  `UnpaidOrderHours` set, unpaid orders are cancelled and the stock put back. Not built: holding stock for a basket before checkout.
  Old open baskets are cleared automatically.
- One currency per store (`PiranhaCommerce:Ecommerce:Currency`, default GBP).
- Quantities are whole numbers in baskets; stock itself supports fractions for channels that need them.
- Order emails and notifications: built; guest checkout rules are the `AllowGuestCheckout` setting.
