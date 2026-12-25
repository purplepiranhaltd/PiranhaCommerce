# Working on PiranhaCommerce

PiranhaCommerce is a commerce engine for .NET, delivered as NuGet packages: a REST API, a Blazor admin and plugins, on SQL Server, Azure SQL
and PostgreSQL. It is **source-available** (not "open source"), currently alpha, and meant for community-written plugins, so clear code matters.
The name is always **PiranhaCommerce**, one word. This repository is public: write nothing here that should be private.

Read as needed: [CONTRIBUTING.md](CONTRIBUTING.md), [docs/roadmap.md](docs/roadmap.md) (agreed but not built), [docs/vocabulary.md](docs/vocabulary.md),
[plugins](docs/public/advanced/plugins.md), [migrations](docs/public/advanced/migrations.md), [testing](docs/public/advanced/testing.md).

## Tech Stack
- .NET 10, ASP.NET Core Minimal APIs
- Entity Framework Core 10, with providers for SQL Server (including Azure SQL) and PostgreSQL
- Blazor Server admin
- Blazor static server-side rendering for the sample shop and the promo/docs site
- OpenAPI from ASP.NET Core, with Scalar for the reference page
- ASP.NET Core Identity for staff; JWT bearer tokens or API keys for the API; shoppers have separate accounts
- Testing with xUnit, in three projects: `Core.Tests` (unit tests and the layout rule), `IntegrationTests` (behaviour) and `Site.Tests` (the promo
  and docs site). Integration tests boot the sample app with `WebApplicationFactory` against throwaway databases (LocalDB by default; CI also
  runs PostgreSQL).
- Test doubles are written by hand (no mocking library). There are no browser or Blazor component tests, so check visual changes by hand.

## Commands

```
dotnet build                                        # warnings are errors
dotnet test                                         # needs SQL Server LocalDB; the whole suite takes several minutes
dotnet test tests/PiranhaCommerce.IntegrationTests --filter "FullyQualifiedName~Shipping"
dotnet run --project samples/PiranhaCommerce.Web    # http://localhost:5280/ (shop), /admin, /scalar (API reference)
pwsh -File build/verify-packages.ps1                # pack, then build and smoke-test a consumer app
```

A running sample app locks the DLLs, so stop it before building. Stop only programs you started yourself.

## Code layout

- **One type per file, named after the type**, records and enums included. A part of a partial class is `Type.Part.cs`. A test enforces this.
- **A plugin package has its plugin class at the root** (for example `SmtpEmailPlugin.cs`). It registers things; the work lives elsewhere.
- **Larger packages group files into folders by subject** (`Shipping`, `Tax`, `Orders`), not by kind of class. Small ones stay flat.
- **Namespaces follow folders.** A new file takes the namespace of its folder. Much existing code does not yet: see the roadmap.
- When refactoring, move or change, not both in one commit.
- **Code is written in US English** (names in code, API and database). **Content on the sample shop is UK English**, as are admin text and documentation.
  The admin stays UK English until multi-language support (roadmap, "Translations") can offer US English too.
  Some existing names are still UK spellings: use US for new names, and do not rename existing ones until the review in the roadmap.

## Design rules

- **Providers are swappable plugins** (shipping and tax are; sign-in is to follow). The core defines a small interface; a package implements it.
- **Plugin addresses:** the key is the package name without `PiranhaCommerce.`, lower case, each dot a dash, **no dash inside a word**
  (`shipping-royalmail`). Staff API `/api/v1/{key}/`, shopper API `/api/v1/storefront/{key}/`, admin pages `/admin/{key}/`. The core packages are exempt.
  Some older packages do not follow this yet, and nothing enforces it: see the roadmap.
- **Core admin page addresses follow the menu** (for example `/admin/promotions/...`).
- **Every API endpoint and admin page names a permission.**
- **No network calls inside the checkout transaction.** Ask outside services in `PrepareAsync`. A provider call with a time limit that may be
  abandoned runs in a scope of its own, so it cannot share the caller's database context.
- **Never charge nothing by accident:** if tax or shipping cannot be worked out, refuse the sale.
- **Never log buyer postcodes or addresses**, or a provider's exception message: log its key and the exception type. Only postcodes are sent to
  the postcode service, and only while the "nearest" rule is chosen.
- **Email** is a key plus variables; the installed sender owns the words. Variable names are a public contract.
- Sign-in rate limiting matches request **paths**: check it when moving a sign-in address.
- Keep the "Built on PiranhaCommerce" notice in the admin and the sample shop.

## Database and migrations

- The host owns migrations. After a model change add one for **each** provider (see the migrations guide).
- In SQL Server migrations, run hand-written SQL through `EXEC(N'...')`. The deployment applies one idempotent script, which otherwise can fail to
  compile once a column it mentions has gone.
- **The `PiranhaCommerce` LocalDB database holds real working data.** Running the sample applies migrations to it. Never delete or reset it; use a
  throwaway database for experiments. Tests make and drop their own.

## Working agreements

- **A feature or behaviour change updates `docs/public` and its tests in the same commit.** Keep each commit to one purpose.
- Add integration tests for behaviour, and run the whole suite before calling something finished.
- **Agree the approach first** for a breaking change, a large change, or anything that changes who is allowed to do what (permissions, password
  resets, returns).
- **Commit, push, tag a release or approve a production deployment only when asked to.** Work goes straight to `main`.
- When asking for approval, name each action and what it affects.
- Record ideas and later work in `docs/roadmap.md`.

## Releases and deployment

- A push to `main` runs CI, then deploys the websites to staging. Production waits for approval, and a waiting run holds up later ones.
- A `v*` tag publishes the packages to nuget.org and creates a GitHub release. **A published version can never be replaced.**
- Release notes are generated from pull requests, so direct pushes leave them empty: add upgrade notes and breaking changes by hand.
