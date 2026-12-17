# PiranhaCommerce

A commerce engine for .NET, delivered as NuGet packages. Source-available under the [PiranhaCommerce Attribution Licence](LICENSE): free to use and change, with a "Built on PiranhaCommerce" notice on every page; a Commercial Licence removes the notice. See [licensing](docs/public/getting-started/licensing.md).

PiranhaCommerce is built to be extended. One shared database model, a REST API for everything, a Blazor admin, and plugins that add their own pages, tables and settings. It runs on **SQL Server, Azure SQL and PostgreSQL**, and the sample shop (Petalwick) shows a complete store.

## Status

**Alpha (0.1).** The core is built and tested (catalogue, customers, baskets and orders, prices and discounts, shipping, payments through Stripe, email, webhooks, audit, staff roles and API keys, two-factor sign-in), and the packages are published to nuget.org as prereleases; details may still change between them. The [documentation](docs/public/index.md) describes what exists today.

## Licence and contributing

- **Free to use and change**, including for a business, as long as every page shows "Built on PiranhaCommerce": [Attribution Licence](LICENSE).
- **Remove the notice** with a [Commercial Licence](COMMERCIAL-LICENSE.md): £400 once per domain, with discounts for agencies. See [pricing](https://piranhacommerce.com/pricing).
- **Contributions** are welcome: read [CONTRIBUTING.md](CONTRIBUTING.md) first. Report security problems privately, as described in [SECURITY.md](SECURITY.md).

## Documentation

The documentation covers installation, your first store, configuration, every feature and advanced setup. It is Markdown in
[`docs/public`](docs/public/index.md), served by the site in `site/PiranhaCommerce.Site` (at `docs.<your domain>`, or under `/docs`).

- Start here: the [quickstart from NuGet](docs/public/getting-started/quickstart.md), [installation](docs/public/getting-started/installation.md) and [your first store](docs/public/getting-started/first-store.md).
- Features: [catalogue](docs/public/guides/catalogue.md), [customers](docs/public/guides/shoppers.md), [baskets and orders](docs/public/guides/baskets-orders.md),
  [prices and discounts](docs/public/guides/pricing.md), [shipping](docs/public/guides/shipping.md), [payments](docs/public/guides/payments.md),
  [email](docs/public/guides/email.md), [reviews, wishlists and suggestions](docs/public/guides/engagement.md), [reports, webhooks and audit](docs/public/guides/operations.md).
- Advanced: [plugins](docs/public/advanced/plugins.md), [migrations](docs/public/advanced/migrations.md), [hosting](docs/public/advanced/hosting.md), [testing and CI](docs/public/advanced/testing.md).

**Changing a feature means changing its page in `docs/public` in the same commit.** A test in `tests/PiranhaCommerce.Site.Tests` fails if a page, link or heading anchor is broken.
`docs/roadmap.md` and `docs/vocabulary.md` are internal and are not published.

## Packages

| Package | Purpose |
|---|---|
| `PiranhaCommerce.Core` | Domain base types, plugin model, admin extension contracts. No ecommerce concepts, so an EPOS can reuse it. |
| `PiranhaCommerce.Data` | EF Core `PiranhaCommerceDbContext`; packages contribute entities via `IModelContributor`. |
| `PiranhaCommerce.Data.SqlServer` | SQL Server + Azure SQL (priority target). |
| `PiranhaCommerce.Data.PostgreSql` | PostgreSQL. |
| `PiranhaCommerce.Api` | REST API host plumbing and `IApiEndpointContributor` (OpenAPI included). |
| `PiranhaCommerce.Admin` | Blazor admin (Razor class library): menu + slots that plugins contribute to. |
| `PiranhaCommerce.Catalog` | Products shared by every sales channel (name, SKU, price), with API. Channels never add columns to it. |
| `PiranhaCommerce.Catalog.Admin` | Product list/edit pages. |
| `PiranhaCommerce.Storage.LocalDisk` | Where uploaded files (product pictures) live: a folder on the server (`PiranhaCommerce:Storage:LocalDisk:Path`, default `App_Data/files`). Back it up; share it or use Azure Blob when there are several servers. |
| `PiranhaCommerce.Storage.AzureBlob` | The same, in an Azure storage container (`PiranhaCommerce:Storage:AzureBlob:ConnectionString`, or `AccountUri` to use the host's Azure identity, and `Container`). Use instead of LocalDisk, not with it. |
| `PiranhaCommerce.Imaging.Skia` | Reads image sizes and makes smaller copies when a picture is uploaded, with SkiaSharp (MIT licensed). Optional: without it the original is stored as it is. |
| `PiranhaCommerce.Customers` | Customers and their address books, shared by every sales channel, with API. Customers are not admin users. |
| `PiranhaCommerce.Customers.SocialSignIn` | Shopper sign-in with Google, Microsoft, Apple or any OpenID Connect provider, by ID-token exchange. Optional, and inert until a provider is set. |
| `PiranhaCommerce.Customers.SocialSignIn.Admin` | Linked social accounts on the customer page, with unlink. |
| `PiranhaCommerce.Customers.Admin` | Customer list/edit pages and an address book panel (contributed through the `customer.edit.panels` slot). |
| `PiranhaCommerce.Ecommerce` | Online store layered on the catalogue: listings (`ecom.ProductListing`), baskets, checkout and orders. Needs Catalog and Customers. A future `PiranhaCommerce.Epos` is a sibling with its own tables. |
| `PiranhaCommerce.Ecommerce.Admin` | Order list and detail pages, plus an "Online store" panel on the product edit page through the `ProductEditPanels` admin slot. |
| `PiranhaCommerce.Audit` | The audit log: who changed what and when, for every record marked `[Audited]`. Optional. |
| `PiranhaCommerce.Audit.Admin` | The System > Audit log page. |
| `PiranhaCommerce.Webhooks` | Signed, retried notifications to other systems when orders, payments and shipments change. Optional. |
| `PiranhaCommerce.Webhooks.Admin` | The System > Webhooks page. |
| `PiranhaCommerce.Email.Smtp` | Sends email through any SMTP server, with editable templates. Optional: until an email sender is registered, mail is not sent. |
| `PiranhaCommerce.Email.Smtp.Admin` | The Email templates page. |
| `PiranhaCommerce.Email.Mailjet` | Sends email with templates you design in Mailjet. Use it instead of SMTP. |
| `PiranhaCommerce.Email.Outbox` | Stores email and sends it in the background with retries. Optional; add it after your email plugin. |
| `PiranhaCommerce.Email.Outbox.Admin` | The Failed emails page, with Send again. |
| `PiranhaCommerce.Shipping.Manual` | Shipping priced from your own table of rates. Without it (or a carrier package), shipping methods cannot be priced. |
| `PiranhaCommerce.Shipping.Manual.Admin` | The page for setting a method's manual rates. |
| `PiranhaCommerce.Tax.Manual` | Tax from your own table of rates per tax class and country. An online shop needs exactly one tax provider: this, or one of your own. |
| `PiranhaCommerce.Tax.Manual.Admin` | The page for setting those rates. |
| `PiranhaCommerce.Payments.Stripe` | Card payments through Stripe Checkout, refunds and disputes. Inert until its keys are set. |

## Run the sample

Requires the .NET 10 SDK and SQL Server LocalDB.

```
dotnet run --project samples/PiranhaCommerce.Web      # http://localhost:5280/ (shop) and /admin
dotnet build
dotnet test
```
