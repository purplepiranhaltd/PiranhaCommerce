---
title: Catalogue and stock
order: 10
description: Products, categories, barcodes, pictures, variants, stock, locations, transfers and import/export.
---

This guide covers what you sell and where it is held. All of it lives in the shared `PiranhaCommerce.Catalog` package, which every sales channel uses (the online store, and any other channel you add). Each feature has an API under `/api/v1` and a page in the admin. API errors are `400` for invalid input and `409` for a conflict with the data as it stands.

## Categories

Categories form a tree: each has an optional parent (`ParentId`). A product can be in any number of categories.

- Cycles are refused.
- A category that has sub-categories cannot be deleted (`409`).
- `PUT /products/{id}/categories` replaces the product's whole set of categories.

## Brands

A brand is a label a product carries, such as the maker or the house range. A product has at most one. Staff manage them in Catalog > Brands (`/brands` in the API) and choose one on the product's edit page (`GET` or `PUT /products/{id}/brand`).

- A brand has a `name`, `description`, `displayOrder`, an `active` switch and the usual `slug`, `metaTitle` and `metaDescription`.
- Names are unique whatever their letter case ("Fern & Ash" and "FERN & ASH" are the same brand), and slugs are unique.
- A brand that products carry cannot be deleted (`409`). Move the products first, or switch the brand off. A switched-off brand is hidden from shoppers; its products stay on sale.
- A variant has no brand of its own. It shows its parent's, and setting one on a variant is refused.
- `GET /brands/by-slug/{slug}` finds one by address. Each brand reports its `productCount` (main products only).

## Specifications

A specification is a fact about a product with a fixed list of answers: **Finish** (Matte, Satin, Glossy), **Skin type**, **Vegan**. Staff define them in Catalog > Specifications (`/specifications` in the API) and tick a product's answers on its edit page (`GET` or `PUT /products/{id}/specifications`). They appear as a table on the product page, and shoppers can filter listings by the ones marked **filterable**.

- An attribute has a `name`, a `slug`, a `displayOrder` and a `filterable` switch. Add its answers with `POST /specifications/{id}/values`; each value has its own `slug` and `displayOrder`. Answers are a fixed list: a product can only be given a value that exists.
- A product can have several values of one attribute (a cream can suit "Dry" and "Sensitive" skin). `PUT /products/{id}/specifications` replaces the product's whole set with `valueIds`.
- Names are unique whatever their letter case. Value names and slugs are unique within their attribute, so "Dry" can exist under both Skin type and Hair type.
- **A slug is never empty.** Unlike a brand's, leave it out (or on a `PUT`) and it is made from the name: "Skin type" becomes `skin-type`. A name with no letters or digits needs a slug given.
- An attribute or value that products have cannot be deleted (`409`). Remove it from the products first. An attribute nobody uses goes with all its values.
- A variant has no specifications of its own. It shows its parent's, and setting some on a variant is refused.
- They are in the CSV import and export as the `specs` column (see Import and export).

## Tags

A tag is a free-form label on a product: **Summer**, **Gift idea**, **Bestseller**. Where a specification is a fixed list ("Finish" can only be Matte, Satin or Glossy), a tag has no list: naming one on a product makes it when it is new. Use tags for the loose, changing groupings a shop wants to browse by; use specifications for facts shoppers compare.

- Staff add them on the product's edit page (a comma-separated box, with the existing tags to pick from), or `PUT /products/{id}/tags` with `{ "tags": ["Summer", "Gift idea"] }`. A PUT replaces the product's whole set. `GET /products/{id}/tags` reads it.
- Names are matched in any letter case ("summer" is "Summer"), trimmed, and up to 50 characters. A product can have up to 50.
- Every tag has a `slug`, made from its name unless you give one in Catalog > Tags (or `POST /tags`). A name that would give the same slug as a different tag is refused, so nothing is made by accident.
- `GET /tags` lists every tag with its `productCount`. `PUT /tags/{id}` renames a tag on every product that has it (leave the slug out and it follows the name). `DELETE /tags/{id}` takes the label off every product and removes it: unlike a brand, a tag in use can be deleted, because it is only a label.
- A variant has no tags of its own. It shows its parent's, and setting some on a variant is refused.
- They are in the CSV import and export as the `tags` column (see Import and export).

## Slugs and page text

Products and categories have a **slug** (lower-case letters, digits and single hyphens; unique; lower-cased for you), a `metaTitle` and a `metaDescription`. A shop front that routes by address uses `GET /products/by-slug/{slug}` and `GET /categories/by-slug/{slug}`.

A `PUT` replaces these fields, so leaving one out clears it. Not built: a history of old slugs with redirects, and translated slugs.

## Barcodes

A product can have several barcodes. GTIN-8, 12, 13 and 14 codes are checked for a correct check digit and stored left-padded to 14 digits, so a UPC-A code and its EAN-13 form are the same barcode and cannot belong to two products.

Look a product up with `GET /products/lookup?barcode=...`. The barcode is a query value, not part of the path, because Code 128 values can contain `/`.

## Product pictures

Pictures are on a product's Pictures panel in the admin, or under `/products/{id}/images`. They need a storage package (`IFileStore`); the sample host uses local disk.

**Uploading.** Send `multipart/form-data` with `file` and an optional `altText`. The type is decided from the file's own bytes: JPEG, PNG, WebP or GIF. SVG is refused because it can carry script. Limits are `PiranhaCommerce:Images:MaxBytes` (10 MB) and `PiranhaCommerce:Images:MaxPerProduct` (20).

**What happens to the file.** With an imaging package installed, the picture is read (a file that cannot be read is refused), turned upright using its camera orientation data, and smaller copies are made (`PiranhaCommerce:Images:Sizes`, default `160,480,1024` on the longest side, never enlarged).

**Managing pictures.** The first picture is the main one. `PUT .../images/order` sets the order, `PUT .../images/{id}` changes the alt text, and `DELETE` removes the picture and its files. Deleting a product removes all of its pictures. A variant with no pictures of its own returns its parent's, marked `inherited`.

**Showing them.** A shop front fetches a picture with no sign-in, at the `url` in its description. `GET /api/v1/storefront/guest/product-images/{id}?width=300` returns the smallest made size at least that wide (or the original), with an `ETag` and a day of caching.

A picture is found by its own unguessable id, so it stays reachable when its product is unpublished. Treat the address as the secret.

Not built: cropping, watermarks, video, bulk upload, and resizing for pictures uploaded before an imaging package was added.

## Options and variants

A product that comes in options (Size, Colour, Shade) has **options** with their values, and a **variant** for each combination. They are under `/products/{id}/options` and `/products/{id}/variants`, and in the admin on the product's Options and variants panel.

Create the options, then make the variants all at once (`POST .../variants/generate`) or one at a time (`POST .../variants`, with one value per option).

**A variant is an ordinary product.** It has its own SKU, price, stock, barcodes and listing, and its name is the parent's plus its values ("Tee - M / Blue"). Because of that, stock, baskets, orders, sales and group prices need no special cases for variants.

**The parent is not for sale.** The product that holds the options is the parent. It carries the shared name, description and categories, and it cannot be bought itself: adding it to a basket is refused, so add a variant.

**Rules**
- At most 3 options, 50 values per option and 200 variants.
- These are refused with `409`: removing a value or option that is in use, deleting a parent that has variants, adding options to a variant, and adding an option once variants exist.
- A new variant copies the parent's online listing (published, tax class, weight) and its description, but not its categories. A category sale or group category discount reaches variants through the parent's categories.
- A sale or group price that names the parent product does **not** cover its variants. Name the variants, or use a category.

`GET /products/{id}/variants` returns a parent's options and variants, or, for a variant, its parent and values. A variant has its own pictures.

Not built: pricing a variant as an adjustment to the parent's price, renaming values, and variants updating their name when the parent is renamed. A shop front reads variants through the catalogue endpoints described in [Building a shop front](storefront.md).

## Stock

Each product has a quantity (to four decimal places, so goods sold by weight work). The quantity changes only through **adjustments**, and every adjustment is recorded in an append-only ledger (`StockMovement`) with its reason, the user, and the balance afterwards.

- Adjustments are atomic and safe when many happen at once or a request is retried after a transient failure.
- Stock cannot go below zero by default. A caller that must record physical reality, such as an EPOS till selling something the system thought was gone, passes `AllowNegative`.
- A product with stock history cannot be deleted (`409`), because the ledger is an audit trail.

### Locations

Stock is held per **location**: a warehouse, a shop, a van. A default location always exists and is used whenever a caller names none, so a single-site shop never has to think about locations. Locations are deactivated, never deleted. Each movement records the balance at its own location.

Locations form a **tree** with the default one at the top (admin: Business > Locations), so a business can group them as it is organised: stores inside regions, or an online shop and several warehouses side by side.

- Each location, the top one included, either **holds stock** or only groups others. Adjustments and transfers are refused at one that does not hold stock.
- A location can have a **postcode** (a UK one, tidied to `NR1 3QN` form; a typo is refused). It is only used by the [nearest rule](#nearest-to-the-customer). `POST` and `PUT /stock-locations` take `postcode`: left out it is unchanged, empty it is cleared.
- `POST` and `PUT /stock-locations` take `parentId` and `holdsStock`. Leave them out and a new location goes under the top one and holds stock; an update leaves them as they were.
- **Holds stock** cannot be turned off while the location still has stock, or has a transfer on the way to or from it.
- A location cannot be moved inside itself or anything inside it, and the top one cannot be moved or deactivated. To deactivate a location, first deactivate or move those inside it.
- A location that [supplies online orders](#locations-that-supply-online-orders), or still has orders waiting to be sent, stays active and keeps holding stock.
- The stock column of an import and export is the top location's, so remove it if that location holds no stock.

A role can be given at one location, and passed down to those inside it: see [Roles at a location](staff.md#roles-at-a-location). Adding or changing locations needs `stock.adjust` at every location.

### Locations that supply online orders

Under **Orders > Online supply** you tick the locations that send online orders and put them in order of preference (`GET` and `PUT /online-supply` with `locationIds`, most preferred first, and optionally `rule`: `priority`, `staff` or `nearest`, and `locationsAnswerReturnRequests`; changing it needs `settings.manage`). Until you do, there is one: the top location, or the one named in the older `PiranhaCommerce:Ecommerce:StockLocationId` setting, which saving this page replaces.

- **The shop offers what they hold between them.** Stock anywhere else is not for sale online.
- **Each order takes its stock when it is placed.** The whole order comes from the most preferred location that has all of it. If none does, as few locations as possible are used, splitting a line if need be. With more than twelve supplying locations they are simply used in order.
- **Where it came from is kept with the order** and shown to staff only (`GET /orders/{id}/allocations`, each row with `canFulfil` for the person asking; the choices have `canDecide`). Shoppers are not told.
- **Changing the list leaves placed orders alone.** They are sent from, cancelled back to and returned to the locations they took from.
- **Your own rule.** Register an `IOrderAllocationRule` and it can be chosen on the same page. Its answer is checked: each line exactly its quantity, from supplying locations, within what they have. Return `true` from `NeedsConfirmation` to have staff confirm its choices.

#### Nearest to the customer

The third rule built in (`nearest`). It works as priority order does, one location if any has it all, otherwise as few as possible, but **between equal choices the location nearest the buyer wins**, then the one higher in the list. "Fewest parcels first" is deliberate: a far warehouse that has everything beats two near ones that would split the order.

- **Give each supplying location a postcode** under Business > Locations. One without a postcode is treated as furthest away. With this rule chosen, the Online supply page flags a postcode the service does not know, so a typo does not quietly turn this back into priority order.
- **UK only for now.** If the delivery address is not in the UK (country `GB`), has no usable postcode, or the postcode service does not answer within a few seconds, the order is simply sent by priority order. Checkout never fails because of it.
- **Privacy: while this rule is chosen, the buyer's postcode, and nothing else about them, is sent to the postcode service** (postcodes.io by default), and each supplying location's postcode too. Say so in your privacy notice. Nothing is sent under the other rules. Answers are kept in memory (a found postcode for a month, a failure for ten minutes), so each is asked about once.
- **Settings and your own lookup.** `PiranhaCommerce:Ecommerce:PostcodeLookup:BaseUrl` (default `https://api.postcodes.io`; point it at your own copy of the open-source service to keep postcodes inside your network) and `TimeoutSeconds` (default 3). To use another service or your own data, register an `IPostcodeLocator` (`services.AddSingleton<IPostcodeLocator, T>()`); it receives only a postcode and returns a latitude and longitude, or null.
- **Your own rule** can ask for something before the order is placed: `IOrderAllocationRule.PrepareAsync` runs outside the database transaction, only for the chosen rule, and its answer arrives as `AllocationRequest.Prepared`.

#### Who sees and sends an order

Orders follow the stock. A person who holds `orders.view` at a location sees the orders that location supplies, and one who holds `orders.fulfil` there sends, and takes back, only that location's items. See [Staff](staff.md#orders-at-a-location) for giving the roles.

- **Seeing.** An order is supplied by the locations it took stock from, so a split order is seen by each of them. An order outside someone's area is answered as not found everywhere it can be asked for: the list, the order, its payments, shipments, returns, disputes and where-from details. An order with nothing recorded (placed before locations took part, or with nothing to take) counts as supplied by where online orders took stock from then: the top location, or the older `StockLocationId`.
- **Sending.** `POST /orders/{id}/shipments` from someone who fulfils at some locations sends only what those locations supply: "everything" means their own items, and the order stays open until the rest has gone. Naming a location they do not fulfil for is refused (`403`).
- **Taking back.** A return is recorded only by someone who fulfils for every location that sent the items.
- **Moving stock** between supplying locations (see below) needs `orders.fulfil` at both the location it leaves and the one it goes to. Confirming an order that is waiting for a decision needs it at every location that still has something to send.
- **Moving on.** Someone limited to some locations may start work on an order they supply, and mark it completed only when everything still to be sent is theirs. **Cancelling a whole order, taking or starting a payment, and refunding need the permission for the whole business**; so do the baskets, vouchers, disputes and unreconciled-payment lists.
- **Return requests** from buyers are answered by staff who fulfil at every location by default. On **Orders > Online supply**, tick **Staff at a location may answer return requests for the items it supplies** (`locationsAnswerReturnRequests` on `PUT /online-supply`) and staff at a location see and answer the requests on orders they see, but only those whose items came wholly from locations they fulfil for.
- **Not limited:** shoppers (their own orders as ever), the shop itself, administrators, and anyone who holds the permission for the whole business.

#### Staff decide
The second rule built in. Stock is still set aside by priority order the moment an order is placed, so it cannot be sold twice, but the order then **waits for a decision**: it cannot be sent or marked completed until someone has confirmed where it comes from, or moved it. The order list marks those waiting and can show only them (`GET /orders?awaitingAllocation=true`). Changing the rule leaves placed orders as they are: one already waiting still needs its decision.

#### Moving an order's stock

Under either rule, items not yet sent can be moved to another supplying location from the order page (needs `orders.fulfil`). The stock goes back on one shelf and comes off the other together, each shown in the stock ledger as **Order moved**, and is refused if the new location has not got it.

- `GET /orders/{id}/allocations/choices`: for each item still to send, what is set aside where and what else each location has.
- `PUT /orders/{id}/allocations` with `shares` (`orderLineId`, `locationId`, `quantity`). The shares for an item must add up to what is left to send; items not listed stay as they are. Send no shares to confirm things as they are.

### Low stock alerts

The Low stock page (`GET /stock/low?threshold=`) lists what is at or below a level when someone looks. To be **told**, set `PiranhaCommerce:Ecommerce:LowStockAlertLevel` (for example `5`) and `PiranhaCommerce:Ecommerce:AlertEmail` (one or more addresses, comma-separated), with an email package registered. The shop then emails that address one digest of the products that have newly run low.

- "Low" is the same measure as the Low stock page: what is on hand across every location, counting each variant on its own. Stock sent on a transfer and not yet received is not counted.
- Only products that are on sale are included, so a draft you are still setting up does not nag. Putting it on sale while it is low tells you then.
- **Once per dip.** A product is told about once. It is told about again only after it has been restocked above the level and then falls to it again, so a slow seller does not send the same email every check.
- It checks every `LowStockAlertPollSeconds` (default 900; `0` turns it off), or call `ILowStockAlerter.RunOnceAsync` from your own scheduler. Several copies of the shop can run it: each product is claimed once.
- A send that fails is not forgotten: nothing is marked as told, and the next check tries again.
- The email is template `alert.low-stock` (editable like the others) with `level`, `count` and `products`, a list where each has `name`, `sku`, `quantity` and `productId`.
- Not built: a level per product (one level covers the shop), and an email per product.

### Negative stock report

`GET /stock/negative`, or Reports > Negative stock in the admin, lists every product and location below zero. It exists for channels such as EPOS that must record a sale even when the system thought it had none. A product drops off the list once a recount brings it back to zero or more.

### Moving stock between locations

Transfers (`/stock/transfers`, admin: Inventory > Stock transfers) move stock in two steps, by two people.

1. **Send.** `POST` creates the transfer. The stock leaves the sending location at once (refused if there is not enough) and the transfer is **in transit**: on neither shelf, but listed at `GET /stock/in-transit` (per product and route) and shown as `inTransit` on a product's stock level.
2. **Receive.** `POST /{id}/receive` adds what arrived to the receiving location. By default a different user must receive it (`PiranhaCommerce:Stock:AllowSameUserToReceive` allows the same one). To say that less or more arrived than was sent, send `{ "lines": [{ "productId", "quantity" }] }`. The transfer is then flagged (`hasDiscrepancy`; filter the list with `?discrepancies=true`).
3. **Or cancel.** `POST /{id}/cancel` while it is in transit puts the stock back.

Every step is a ledger movement ("Transfer sent", "Transfer received", "Transfer cancelled") carrying the `TRF-` reference and the user. A transfer is received or cancelled exactly once, however many people try at the same moment. The admin menu shows how many are in transit.

### Limiting staff to locations

Adjusting stock, and sending, receiving and cancelling transfers, can be limited to certain locations for each person: see [Roles at a location](staff.md#roles-at-a-location). Anything else gets `403`. The location is named on each action, so there is no choose-a-location step at sign-in.

## Import and export

Catalogue data moves in and out as CSV: `GET /products/export?search=` and `POST /products/import` with a `file` (admin: Catalog > Import and export). **Start from an export**, so your columns and values are right.

### The file

One row per product. The columns are:

`id, sku, parent_id, parent_sku, name, description, price, slug, meta_title, meta_description, categories, brand, specs, tags, barcodes, stock, option1_name, option1_value`, and the same pair for options 2 and 3.

The online store adds `published, tax_class, weight_grams`. A package adds its own columns with `IProductImportExtension`. A column the importer does not know refuses the file.

The `brand` cell holds a brand's name. A name that matches an existing brand in any letter case uses it; a new name makes the brand. A blank cell leaves the product's brand alone and `[clear]` removes it. A variant row must leave it blank, because a variant uses its parent's brand.

The `specs` cell lists a product's answers as `Attribute: Value` entries joined by `|`, for example `Finish: Matte | Finish: Satin | Skin type: Dry` (names in any letter case; the first colon splits attribute from value). A blank cell leaves them alone, a list replaces the product's whole set and `[clear]` removes them all. Unlike brands, **the import never makes a specification**: attributes and values are a fixed list, so an unknown one fails that row. Create them first in Catalog > Specifications. A variant row must leave the cell blank, because a variant uses its parent's.

The `tags` cell lists tag names joined by `|`, for example `Summer | Gift idea`. A blank cell leaves a product's tags alone, a list replaces the whole set and `[clear]` removes them all. Like brands, and unlike specifications, **the import makes a tag the file names when it is new**, since tags have no fixed list. A variant row must leave the cell blank.

### How rows are read

| Rule | Detail |
|---|---|
| Matching | A row is matched by `id`, else by `sku`. It is updated if it exists, otherwise created (a new product needs a name and a price). |
| Blank cells | A **blank cell leaves the field alone**. Write **`[clear]`** to empty it. |
| Missing columns | A column that is not in the file is not touched. |
| Variants | A variant is a row with `parent_sku` (or `parent_id`) and its `optionN_name` and `optionN_value`. The parent's options and values are made when missing, and the variant's own price, SKU and so on are set. A file may list variants before their parent. |
| Categories | Paths such as `Clothing > Tees`, separated by `|`. Missing categories are made. Variants take their parent's. Names containing `>` or `|` cannot be written as a path. |
| Barcodes | Separated by `|`. |
| Stock | The quantity wanted at the default location. The difference is recorded as an "Import" movement, so importing the same file twice moves nothing. |
| Numbers and text | Decimals use a full stop. The reader copes with Excel's semicolon separator, a byte order mark and quoted line breaks. The export writes UTF-8 with a byte order mark. |
| Formulas | Free text starting with `=`, `+`, `-` or `@` is written with a leading apostrophe, and the apostrophe is taken off on import, so a spreadsheet never runs it as a formula. |

### Checking before saving

Every import first runs all its rows inside a transaction that is rolled back, so what it reports is what would happen: `created`, `updated`, or `failed` with the reason, by spreadsheet row.

- By default, **one bad row means nothing is saved**.
- `skipInvalid=true` saves the good rows.
- `dryRun=true` only checks.

A saved row is applied on its own, so a failure that appears only then (the data changed in the meantime) leaves the rest done and is reported.

### Limits

`PiranhaCommerce:Catalog:Import:MaxRows` (5000) and `MaxBytes` (10 MB). The stock column needs access to the default location, so a user limited to other locations is refused.

Not built: stock at other locations, pictures, prices for customer groups, Excel (`.xlsx`) files, and an import that runs in the background for very large files.
