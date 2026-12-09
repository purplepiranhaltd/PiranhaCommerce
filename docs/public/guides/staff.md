---
title: Staff and permissions
order: 95
description: Roles, what each permission allows, the staff page, and how a package adds its own permission.
---

This guide covers who on your team can do what. Every member of staff has one or more **roles**, and a role is a list of **permissions**. The admin and the API both check them on every call.

## Roles

- **Administrator** is built in. It can do everything, including anything a package adds later, and it cannot be edited or deleted.
- **Everything else is a role you make.** Open **Staff > Roles** in the admin, choose **New role**, name it and tick what it may do. **Add suggested roles** shows four starting points (Fulfilment, Catalogue editor, Customer service and Viewer) and what each may do, and adds the ones you do not have once you confirm. Add people with **New person** on **Staff > People**, and change someone's email address, name, roles or whether they are active with the edit button beside them. The email address is what they sign in with. If you change the address of the account named in `PiranhaCommerce:SeedAdmin`, change the setting too, or an administrator is created again under the old address at the next start.
- **No role means nothing.** Someone with no role can sign in but sees no menu and every page says they are not allowed. This is deliberate: new staff start with nothing.
- **A role with people in it cannot be deleted**, whether they hold it for the whole business or at a location. Move them first.
- **There is always an administrator.** The last active administrator cannot be switched off, removed or demoted. Nobody can switch their own account off, or change their own roles in a way that stops them managing staff: another person who manages staff has to do it.
- **Nobody hands out more than they have.** Someone who manages staff can give or take away only roles whose permissions they hold themselves, can add to a role only permissions they hold, and can change an account (email, name, password, two-factor, on or off) only if they could give every role that person has, because whoever can reset a password can become that person. So whoever manages staff usually needs a role that also holds what their people do.
- **Only an administrator touches administrators.** Managing staff does not let someone give or take away the Administrator role, change an administrator's details, password or two-factor, or make, change or revoke an API key that holds the role.

Changes take effect within seconds, without the person signing in again, because permissions are looked up from the database on each request and never stored in the sign-in token. Switching someone off cuts them off at once.

## Roles at a location

The roles chosen for a person are for the **whole business**. Where you have more than one [location](catalogue.md#locations), open the person on **Staff > People** to say where their stock and order work applies.

- **The stock and order permissions in their roles apply at every location** is ticked to begin with. Untick it for someone who should only work at the places you list. Everything else in their roles still applies. Unticked, a whole-business role no longer lets them see all orders or open the baskets, vouchers and payments pages: they see the orders of the places listed.
- **Add a location** gives a role at one place, optionally **and every location inside it**: a regional manager gets their region and passes it down to its stores; a shop assistant gets just their shop. Someone can have several.
- A role given at a location counts there **only for its per-location permissions**, `stock.adjust`, `stock.transfer`, `staff.manage`, `orders.view` and `orders.fulfil`, and for what those include (seeing the catalogue, seeing orders). Any other permission in the same role does nothing unless the person also holds the role for the whole business.
- The menu and pages show what a person can do somewhere. Whether they can do it at a particular place is checked when they try, in the admin, the API and imports alike.
- An import's stock column writes to the top location, so it needs `stock.adjust` there.
- **Administrators** can always do everything everywhere, and cannot be limited.

### Managing staff at a location

`staff.manage` from a whole-business role covers everyone (it is not narrowed by unticking the stock box). Given in a role **at a location**, it covers only that place, or that place and everything inside it when the role passes down. Such a manager:

- **sees only the people with a role there.** Head office, other stores and anyone with no role are not listed, and cannot be opened by address either;
- **adds new people** with a role at their location, and no whole-business roles;
- **brings in someone who works elsewhere** with **Add someone who works elsewhere** on **Staff > People**, by typing their email address. This suits cover: add them, and remove the role when they go back. The person must be switched on and already have a role somewhere, and nothing else about them changes;
- **changes only the roles at their own locations.** Roles a person has at other locations are not shown or touched (their whole-business roles are listed);
- **changes the account only of people who work nowhere else.** For someone shared with another store or head office, that is left to whoever manages them all;
- cannot change their own roles at a location, and has no **Roles** page or **API keys**.

On the API the same rules apply to the caller. `GET` and `PUT /staff/{userId}/assignments` read and replace this: `{ "businessRolesEverywhere": false, "assignments": [{ "locationId": "...", "roles": ["Stock clerk"], "passDown": true }] }`. The older `PUT /staff/{userId}/locations` with `{ "locationIds": [...] }` still works: it limits the person to those places, where their whole-business roles apply, and replaces anything set the new way. Limits set that way before upgrading carry on unchanged, with one exception: an **administrator** who was limited to locations no longer is. To keep them limited, give them another role instead of Administrator.

## The permissions

| Permission | What it allows |
|---|---|
| `catalog.view` | See products, categories, brands, stock, discounts, sales and promotions. |
| `catalog.edit` | Change products, categories, brands, tags, specifications, images, variants and imports. |
| `prices.manage` | Change prices, price breaks, group prices, discounts, sales and promotions. |
| `stock.adjust` | Adjust stock and manage stock locations. Per location. |
| `stock.transfer` | Send, receive and cancel stock transfers. Per location. |
| `orders.view` | See orders. Per location: at a location, the orders that location supplies. Held for the whole business it also shows baskets, vouchers, disputes and unreconciled payments. |
| `orders.create` | Place an order on a customer's behalf. |
| `orders.fulfil` | Move an order through its stages, ship it and record a return. Per location: at a location, only the items that location supplies. Held for the whole business it also cancels orders, records and starts payments, and decides return requests (or at a location, when the shop allows that). |
| `orders.refund` | Refund, handle disputes and resolve unreconciled payments. Whole business only: it needs `orders.view` for the whole business too. |
| `vouchers.manage` | Issue and change gift vouchers. |
| `customers.view` | See customers, groups, reviews and wishlists. |
| `customers.manage` | Change customers, groups and sign-in state; erase a customer. |
| `reviews.moderate` | Approve, hide, reply to and delete reviews. |
| `settings.manage` | Shipping, tax and email templates. |
| `reports.view` | Reports. |
| `audit.view` | The audit log. It is separate because it shows who did what. |
| `webhooks.manage` | Webhook endpoints and deliveries. |
| `staff.manage` | Add and change staff and give them roles. Held for the whole business it also covers roles and API keys. Per location. |

Some permissions include another, so you do not need to tick both: editing the catalogue, adjusting or transferring stock, and managing prices all include seeing the catalogue; creating, fulfilling or refunding orders and managing vouchers include seeing orders; managing customers and moderating reviews include seeing customers.

Reading is controlled too. Someone with only `orders.fulfil` sees orders but not the catalogue, customers or reports. The shipping, tax and email-template pages are visible to any member of staff who has at least one permission, but only `settings.manage` can change them. A page or endpoint that names no permission at all is for administrators only.

### Orders at a location

Orders follow the stock (see [Who sees and sends an order](catalogue.md#who-sees-and-sends-an-order)). Give someone `orders.view` and `orders.fulfil` in a role **at a location** and they work with the orders that location supplies. Someone who holds them for the whole business (or ticks "apply at every location") sees every order, and the shop itself (the storefront, an order expiring, a till) is never limited. Refunding, cancelling a whole order, taking payments and the wider pages need the permission for the whole business. Answering return requests does too, unless the shop allows locations to (see the same page).

## The API

The API enforces the same permissions. Call `POST /api/v1/auth/token` as the person and the token works for exactly what their roles allow, as they change. A call without the permission returns `403`. An endpoint a package adds without naming a permission is treated as administrator-only, so a forgotten annotation fails closed.

## Two-factor sign-in

Two-factor sign-in is **compulsory for all staff, whatever their role**. The first time someone signs in (including the first administrator) the admin takes them to the **Sign-in security** page (later, choose **My account** under your name at the foot of the menu), and that is the only page open to them until they have set it up: choose **Set it up**. Scan the QR code with an authenticator app on your phone (or type in the key shown beside it), type the six-digit code it shows, and you are given ten recovery codes. Keep them somewhere safe; each works once if you lose your phone, and they are shown only then.

- **At sign-in** the admin asks for the code after the password. The API does the same: if the password is right but the person has two-factor on, `POST /api/v1/auth/token` answers `401` with `{ "error": "two_factor_required", "message": "..." }`; send the request again with `"code": "123456"` (a recovery code works too). For an integration, use an API key instead, which has no code to type.
- **Guessing is limited.** A wrong code counts towards the same lockout as a wrong password, and a correct password on its own does not clear that count.
- **It cannot be turned off** while it is compulsory. Making new recovery codes needs a current code, so someone at an unlocked screen cannot do it.
- **The API** gives a person no token until they have set it up in the admin: `POST /api/v1/auth/token` answers `403` with `{ "error": "two_factor_setup_required", "message": "..." }`. The message says what to do: sign in to the admin and set up an authenticator app, or, for local development only, set `PiranhaCommerce:Staff:RequireTwoFactor` to `false`.
- **API keys are not people** and are not affected.
- **For local development** set `PiranhaCommerce:Staff:RequireTwoFactor` to `false` (the sample's `appsettings.Development.json` does). Leave it on everywhere else; it is on by default.
- **A lost phone:** use a recovery code, or ask an administrator to open you on **Staff > People** and choose **Reset two-factor**. That discards the old key and recovery codes and records the reset in the audit log. At your next sign-in you set it up again on the new phone. An administrator can never see or set anyone's codes.
- **Shoppers** cannot use it yet.

## Passwords

- **Your own:** choose **My account** at the foot of the menu, then **Change your password**. It asks for your current one.
- **A forgotten one:** someone who manages staff opens you on **Staff > People**, sets a new password and tells you what it is. That also lifts a lockout. There is no "forgot my password" email for staff.
- **Sign-ins already open** are not ended at once by a new password: they lapse within about half an hour, and a page left open can last longer. To cut someone off immediately, switch them off.
- Both are recorded in the audit log, never with the password itself.

## API keys

A key lets another system (a warehouse system, an accounts package) call the API without a person's password. Managing staff for the whole business is needed. Open **System > API keys**, say what the key is for, tick the roles it acts with and choose **Make key**. The key is shown once; copy it then, because only a fingerprint is kept and it cannot be read again.

- **Use it** as `Authorization: Bearer pck_...` or as an `X-Api-Key: pck_...` header, on the same `/api/v1` endpoints a person uses. It can do what its roles allow and nothing else: a key with no role can do nothing. Give each integration its own key and the least it needs.
- **It is not a person.** It cannot sign in to the admin, it does not appear in the staff list, and it does not count as an administrator for the "at least one administrator" rule.
- **Changes are recorded under its name** in the audit log.
- **Revoke it** when it is lost or no longer needed: it stops working at once and cannot be switched back on, so make a new one. A key can also be given an expiry date.
- **Changing the key's roles** takes effect on the next call.
- **Storefront calls are not for keys.** A key cannot act as a shopper.

## Adding a permission from a package

Declare it with an `IPermissionContributor`, state what it implies, then use it on your endpoints, pages and services. It then appears in the role editor under your group with no other registration.

```csharp
public sealed class WarrantyPermissions : IPermissionContributor
{
    public IEnumerable<Permission> GetPermissions() =>
    [
        new("warranty.edit", "Edit warranties", "Catalogue", "Set the warranty on a product.", Implies: [Permissions.CatalogView]),
    ];
}
```

- **API:** `group.RequirePermission("catalog.view")` on the group, and `.RequirePermission("warranty.edit")` on the write endpoints.
- **Admin page:** `@attribute [Authorize(Policy = PermissionPolicies.For("warranty.edit"))]`. A page that names none is for administrators only.
- **Admin menu:** `new AdminMenuItem(..., RequiredPermission: "warranty.edit")`. The entry is hidden from people without it, and a section whose entries are all hidden disappears. Hiding a link is only a courtesy; the page and the service both check as well.
- **Buttons:** wrap an action in `<Can Permission="warranty.edit">...</Can>` (from `PiranhaCommerce.Admin.Components`) to hide it from people who could not use it. The built-in pages do this for every action that changes something: add, edit, delete and save on each list and panel, order actions, refunds, stock, vouchers, reviews, shipping, tax, email templates and webhooks. Buttons that only look (search, paging, history, downloads) stay visible.
- **Service methods:** mark each method that changes something with `[RequiresPermission("warranty.edit")]` on the interface. The admin refuses the call for anyone without it, whichever page made it. Methods that only read need no mark.

A permission about doing something at a place sets `PerLocation: true`, so that a role given at one location grants it only there. The code that does the work must then ask `StaffAccess.HasAt(key, locationId)`: the checks on endpoints, pages and services only know that the person holds it somewhere.

The built-in permission keys are constants on `Permissions`, and the matching policy names are constants on `PermissionPolicies`.

## The audit trail

When the audit package is installed, creating, changing or deleting a role, giving someone a role, here or at a location, and switching someone on or off are all recorded, with who did it.
