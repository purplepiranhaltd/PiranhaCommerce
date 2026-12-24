---
title: Shipping, returns and refunds
order: 50
description: Shipping methods and the rules for when each is offered, manual rates by destination, weight and basket value, carrier plugins, zones, parcels, returns and refunds.
---

This guide follows an order out of the door and back: how delivery is priced, how parcels are recorded, and how returns and refunds work. Everything here is in the online store package, with API endpoints and admin pages for each part.

## Shipping methods

A shipping method (`/configuration/shipping-methods`; admin: Configuration > Shipping methods) has a name, the **shipping provider** that prices it, and optionally a spend above which it is free. Once any method is active, checkout must choose one. With none, shipping is free.

- **Providers.** A provider is a plugin that answers "what does this method cost for this parcel". `PiranhaCommerce.Shipping.Manual` (below) prices from your own table of rates; a carrier package can ask the carrier. `GET /configuration/shipping-providers` lists those installed; give `provider` when creating a method (left out, it is the only one installed, or `manual`). An update without it keeps the method's provider.
- **What the shop adds on top.** "Free when the basket reaches" and free-shipping discounts apply to whatever the provider charges, so they work with every provider. Both judge the basket on the goods after discounts.
- **A missing provider.** A method whose provider's package has been removed stays listed (marked as not installed) but is never offered, and checkout refuses it.
- **Orders keep their own copy** of the method's name and what it charged, so changing or deleting a method never changes an order.
- **Several at once.** Any number of methods can be active, each priced by its own provider. The buyer is offered every one whose rules (below) allow
  the basket and whose provider can price it, in the methods' list order.

### When a method is offered

Each method can have rules, set on the method itself (admin: **When it is offered** on Configuration > Shipping methods). They work the same whatever the provider,
and are checked before the provider is asked, so a carrier is never called about a method the shop would not offer. Every rule is optional.

| Rule | Field | Offered only when |
|---|---|---|
| Destination | `countries`, `zoneIds` | The address is in one of the countries (two letters) or zones. Both empty: everywhere the provider prices. |
| Weight | `minWeightGrams`, `maxWeightGrams` | The parcel weighs at least / no more than this (each product's weight times its quantity). |
| Basket value | `minGoodsValue`, `maxGoodsValue` | The goods after discounts cost at least / no more than this, the figure "free over" uses. |
| Customer group | `customerGroupId` | The buyer is signed in and a member of the group. |
| Goods it cannot carry | `excludedProductIds`, `excludedCategoryIds` | The basket holds none of these products, and nothing in these categories or their sub-categories. |
| One choice | `optionGroup` | Of the methods with the same group name (any letter case), only the cheapest is shown in the shipping options. |

- **Enforced, not only hidden.** The quote and checkout refuse a method its rules exclude, so it cannot be chosen through the API either. The one
  exception is `optionGroup`: it only tidies the list of options, so a buyer who chooses a dearer method of the group through the API pays for it.
- **Zones drawn by postcode** only match once the buyer has given a postcode. A method limited to such a zone is not offered until then.
- **Saving replaces the whole method.** A `PUT /configuration/shipping-methods/{id}` without a rule clears it (only `provider` is kept when left out). Send back what
  `GET /configuration/shipping-methods` returned, changed where you mean it.
- A zone or customer group that a method is limited to cannot be deleted. Deleting a product or category removes it from the methods' exclusions.
- Not built: limiting a method by the location an order is sent from (for click and collect). The location is chosen when the order is placed, after
  shipping has been priced, so it is not known when the options are shown.

## Manual rates

The `PiranhaCommerce.Shipping.Manual` package (with `PiranhaCommerce.Shipping.Manual.Admin` for its page) prices a method from a table of rates, like nopCommerce's "fixed or by weight and total". Rates live at `/shipping-manual/methods/{id}/rates`. In the admin, choose **Set prices** next to the method; a product's weight is in its Online store settings.

**One price everywhere** is a single row: country `*`, no bands, a price. The admin page has a box for exactly that.

A **rate row** has:

| Part | Meaning |
|---|---|
| Destination | A country, `*` for every other country, or a shipping zone (`zoneId`). |
| Weight band | From the first figure in grams up to, but not including, the second. Empty means no limit. |
| Basket value band | The same, on what the shopper pays for the goods after discounts, before shipping and tax. |
| Price | The fixed amount, **plus** `percentOfGoods`% of the basket value, **plus** `perKg` for each kilogram over the weight band's start (part kilograms in proportion). Rounded to the penny. |

How a row is chosen:

- A basket's weight is each product's weight times its quantity. A product with no weight counts as nothing.
- Rows for the destination country take precedence over the `*` rows. A method uses countries **or** zones, never both.
- Within those, the row whose weight band and value band both hold the parcel sets the price.
- A parcel that no row covers is **not served**: the method is refused at quote and checkout, and left out of the list of options. A method with **no rows at all** is not offered anywhere.
- Two rows for one destination may share a weight band if their value bands differ (and the other way round), but not both overlap.
- Rates are replaced as a whole set (a `PUT`, at most 200 rows). A product's weight is part of its listing, so a `PUT` of the listing without it clears it.
- Setting manual rates on a method another provider prices is refused.

### Upgrading from before shipping providers

Fixed prices and rates used to be part of the online store package. If your host was built before then:

- **Register the manual plugin before you add the migration.** Add `.AddPlugin<ManualShippingAdminPlugin>()` (or `ManualShippingPlugin` without the admin page) first.
  Without it, the migration you generate drops the `ecom.ShippingRate` table and every rate in it.
- **Copy the fixed prices across.** The generated migration drops `ShippingMethod.Price`. Before that line, add the `INSERT` from the sample host's
  `ShippingProviders` migration (`samples/PiranhaCommerce.Web/Migrations` for SQL Server, `samples/PiranhaCommerce.Web.Migrations.PostgreSql/Migrations` for PostgreSQL).
  It gives each method that had no rates one "everywhere" row at its old price. Without it, those methods are no longer offered. Keep the `EXEC(N'...')` round the SQL Server statement: without it, a script made with `dotnet ef migrations script --idempotent` fails on any database that has already had this migration.
- **API:** creating a method no longer takes `price`, and the method no longer returns `price` or `rateCount`; set prices with `PUT /shipping-manual/methods/{id}/rates`.

## Your own carrier

A carrier package implements `IShippingRateProvider` and registers it with `services.AddShippingRateProvider<T>()`. The manual package is the worked example; [Writing a shipping provider](../advanced/plugins.md#writing-a-shipping-provider) explains the parts, including how to ask a carrier without holding up checkout.

To see what a basket can use and what each option costs now, call `GET /baskets/{id}/shipping-options?countryCode=GB` (also under `/storefront/baskets`).
The providers are asked **at the same time**, so the list takes as long as the slowest carrier rather than all of them added together. A provider that takes
longer than `PiranhaCommerce:Ecommerce:ShippingQuoteTimeoutSeconds` (10 by default) is left out of the list, and refused at checkout, rather than holding
up the buyer.

## Shipping zones and carriers

### Zones

A zone (`/configuration/shipping-zones`; admin: Configuration > Shipping zones) groups countries, or only some postcode areas of a country. For example, `GB` with `IV, HS, KW` for the Highlands, `GB` with `BT` for Northern Ireland, and `*` for everywhere else.

- A destination is in one zone only: a country and postcode start can be in just one zone.
- A destination is resolved by the **longest matching postcode start**, then the zone holding its whole country, then the `*` zone.
- Postcodes are compared in upper case without spaces. A start of letters only matches when a digit follows, so `B` means B1 to B99 and not BA, BB or BT. Write `BT` for Northern Ireland.
- A rate row gives a `zoneId` instead of a `countryCode`. A method uses countries **or** zones, never both.
- A method priced by zone serves only the zones it has rows for. It never falls back to a neighbouring zone's price.
- A zone that rates or shipping methods use cannot be deleted. The zone list's `rateCount` counts both.

Pass the delivery `postalCode` to a quote (`QuoteInput`) and to `shipping-options` (the `postalCode` query value). Checkout uses the shipping address's postcode. With no postcode, the country as a whole is used.

### Carriers

A carrier (`/configuration/shipping-carriers`; admin: Configuration > Shipping carriers) has a name and an optional tracking link containing `{tracking}`. Give `carrierId` when recording a shipment, and the carrier's name and a tracking link built from the tracking number are kept on the parcel.

- A `trackingUrl` you give wins over the carrier's.
- A free-text carrier name still works.
- Deleting a carrier leaves parcels already sent as they were.

Not built: rates by item count, a live carrier package, labels, pick-up in store, delivery dates and dimensional weight.

## Sending parcels

Parcels are recorded on the order page in the admin, or with `POST /orders/{id}/shipments`: what left, with an optional carrier, tracking number and https tracking link.

- **Only a Processing order ships.** Leave the lines out to send everything left. Under the [staff decide](catalogue.md#staff-decide) rule, where it comes from must be confirmed first.
- **Completion follows shipping.** When the last item goes, the order becomes Completed in the same transaction. Marking an order Completed by hand records anything not yet sent, as one shipment from each location, so Completed always means everything has been sent.
- **Stock is not touched.** It came off the shelf when the order was placed.
- **Orders split between locations** ([online supply](catalogue.md#locations-that-supply-online-orders)). A parcel leaves one location and holds only what was taken there. Say which with `locationId`; it can be left out when only one location could have sent those items. Sending everything with neither lines nor a location records one parcel from each, each with its own email to the buyer, and the same carrier and tracking number on all of them, so send them one at a time if they differ. The response is the first parcel; `GET /orders/{id}/shipments` lists them all. Staff see each parcel's `locationId`, as does the `shipment.created` webhook.
- **No cancelling after sending.** Once anything has been sent the order can no longer be cancelled, because a cancel would put sent goods back on the shelf. Record a return instead.
- **Safe under concurrency.** Simultaneous parcels cannot send more than was bought, because a conditional update guards each line.
- **What shoppers see.** Their own order's parcels and tracking, without the member of staff who recorded them.

## Returns

A return (`POST /orders/{id}/returns`) records goods when they arrive back, per line, with a reason.

- Only what was sent and not already returned can come back, on Completed orders too.
- Each line is put back on the shelf by default. Untick that for damaged goods: they are recorded but not restocked.
- Goods go back to the location they were sent from. Name another with `locationId` (**Put back at** in the admin) if they arrived somewhere else; that also needs the right to adjust stock there.
- The return **suggests a refund**: the price less its share of any discount, plus tax. Pieces are worked out from the cumulative share, so three returns of one-of-three refund the line exactly. The delivery charge is optional and can be refunded once.
- **A return moves no money.** Refunding is a separate step.

## Refunds

A refund is a payment record. There are two ways to make one:

- **Money returned elsewhere:** `POST /orders/{id}/refunds` records a refund you made some other way.
- **Back through the provider:** when the payment was taken through a gateway that can refund (`IRefundingGateway`, which Stripe implements), `POST /orders/{id}/payments/{paymentId}/refund` sends the money back through the provider and books it with the provider's refund id, so the provider's own webhook is recognised as the same refund.

Rules for provider refunds:

- The amount is capped by what that provider took and has not returned.
- A repeated request with the same `idempotencyKey` is the same refund.
- A refund the provider is still working on is booked when its webhook says it succeeded.
- A refund made in the provider's dashboard is booked automatically. **Do not also record it by hand.**
- A gift voucher's portion is not refunded to a card; use the voucher return instead (see [Payments](payments.md)).

## Returns asked for by the shopper

A signed-in shopper can ask to send back items from their own order.

| Who | Calls |
|---|---|
| Shopper | `POST|GET /orders/{id}/return-requests` and `DELETE /orders/{id}/return-requests/{requestId}` (storefront) |
| Staff | `GET /return-requests`, `POST /return-requests/{id}/approve` or `reject`, and `GET /orders/{id}/return-requests`. Admin: Returns on the order page. |

How it works:

- Only goods that were sent and are not already returned or asked for can be requested. Open requests hold their quantity back. A cancelled order cannot be asked about.
- The shop's alert address is emailed (`alert.return-requested`). Staff approve or turn down with an optional message, and the buyer is emailed (`return.answered`).
- The buyer can withdraw a request nobody has answered.
- **A request moves no stock and no money.** When the goods arrive, record the return as above, naming the approved request (`returnRequestId`) so it is marked Received, then refund as usual.
- Shoppers never see which staff member answered.
- Erasing a shopper clears both sides' notes and withdraws unanswered requests.
