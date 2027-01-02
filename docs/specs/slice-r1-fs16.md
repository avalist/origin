---
revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS16
stories:
  "44":
    kind: story
    story_revision: 2
    depends_on: ["2", "29", "79", "171"]
    dependency_revisions: {"2": 3, "29": 1, "79": 1, "171": 3}
  "45":
    kind: story
    story_revision: 2
    depends_on: ["2", "24", "79", "171"]
    dependency_revisions: {"2": 3, "24": 1, "79": 1, "171": 3}
  "46":
    kind: story
    story_revision: 1
    depends_on: ["44", "45"]
    dependency_revisions: {"44": 1, "45": 1}
  "58":
    kind: story
    story_revision: 2
    depends_on: ["23", "63"]
    dependency_revisions: {"23": 1, "63": 1}
  "59":
    kind: story
    story_revision: 1
    depends_on: ["45", "57", "58"]
    dependency_revisions: {"45": 1, "57": 1, "58": 1}
---

# R1-FS16 — Favorites, follows, brand updates and the following feed

## 1. Objective, scope and non-goals

A signed-in consumer saves products, follows brands, and reads what those brands did lately: new products, products that are back in stock, and short updates that the brands write.

| Item | Included outcome |
| --- | --- |
| US-044 (#44) | Save a product as a favorite on its page, and remove it |
| US-045 (#45) | Follow and unfollow a brand |
| US-046 (#46) | Lists of the consumer's own favorites and followed brands |
| US-058 (#58) | Brands write short updates, operators can hide each one, and restock news is recorded by itself |
| US-059 (#59) | The feed of followed brands |

Not included:

- Favorite buttons on cards and lists. This replaces what [R1-FS13 §5.8](slice-r1-fs13.md) expected.
- Updates on shop pages or for guests, images in updates, and planned publication times.
- Comments, reactions, messages, email, push notifications, and a mark for what is new since the last visit.
- Showing a brand how many followers or favorites it has (R1-FS19).
- A queue of updates for operators (R1-FS18), and complaints about one (R1-FS17).

Everything is L0: Development and test hosts, synthetic data.

## 2. Traceability and prerequisites

- Sources: issues #44, #45 and #58 at source revision 2, #46 and #59 at 1. FEAT-11, FEAT-16; BR-R1-04, BR-R1-16, BR-R1-17; BRD-PD04, BRD-PD09; SR-PD05; TDD-PD04 and [TDD 1.3 §5.5](../TDD.md).
- GitHub [#123](https://github.com/avalist/origin/issues/123) is the parent of these five issues. It was checked on 2027-01-02 and matches the registry.
- External prerequisites #2, #23, #24, #29, #57, #63, #79 and #171 are closed, and their contracts are on `main`. #79 and #171 are new for #44 and #45, because saving is counted and deleting an account deletes what was saved.
- TSP-04 (#92) is still open. This slice caches nothing, so it does not block.

Internal order: US-044 and US-045 → US-046; US-058 → US-059.

## 3. Business rules and acceptance

### When something is shown

- A **product is shown** if it is discoverable by [R1-FS13 §3](slice-r1-fs13.md).
- A **brand is shown** if `public_publishing` is allowed for it, it is approved and not hidden, and it has a shop address. Its storefront can be missing or hidden, and it can be inactive.
- Each is decided again for every request.

### Favorites and follows

- Only a signed-in consumer has them, and only for what is shown when it is added. Adding again changes nothing and is not counted.
- Removing always works, also for something that is hidden, and also if it was removed before.
- An account has at most 500 favorites and 200 follows.
- While `consumer_accounts` is not allowed, adding stops. Lists, the feed and removing still work.
- Nobody else sees them. No brand or operator screen, log or event says who saved or follows what.
- A guest who presses a button is led to signing in and back to the same page, and presses again there.
- Deleting the account deletes both, within about a minute while the worker runs. Totals stay.

### The lists

- Newest first, 24 favorites or 12 brands on a page. Favorites show the card with the price and availability of now.
- Something that is not shown has only the date when it was added, one sentence that is the same for every reason, and the button to remove it. It never has a name, picture or brand.
- It comes back by itself once it is shown again.

### Brand updates

- Written by the owner, or staff with `storefront.manage`, of an approved brand that has a shop address, while `public_publishing` is allowed for it.
- 1 to 500 characters, with line breaks, shown as plain text. An address in it never becomes a link.
- It can name one product of the brand that is published at that moment. The feed shows that product as it is now, and only the text if the product is not shown.
- Live at once. At most 3 new ones for a brand on one day in Bangkok. Deleted ones count.
- Editing the text or product keeps date and place, and the feed marks it as edited. Deleting cannot be undone.
- Deleting works also when the brand may not write.
- An operator can hide one update, or warn about it, as with a product. It stays hidden after an edit, until an operator lifts the action.
- The form says that health claims are not allowed and that everybody who follows the brand can read it.

### Restock news

- A product is **on sale** if a size of its published version is `available` now.
- News is recorded when a product that was on sale stopped being on sale, stayed so for at least 24 hours, and is on sale again. This can happen by a live change, by a new version, or when a version passes its review.
- At most once for a product in 7 days. A restock that is too early is not recorded later.
- A product that was never on sale before gives no news. Nobody can write, change or delete restock news.

### The feed

| Entry | Date | Shown while |
| --- | --- | --- |
| New product | `first_published_at` | The product is shown |
| Back in stock | The moment it was recorded | The product is shown |
| Update | The moment it was first published | The brand is shown and active, the update is neither hidden nor deleted |

- All entries of brands that the consumer follows now, from the last 90 days, newest first, also from before they followed. 20 on a page, with a link to older ones.
- A date never changes. Something hidden returns at its original place.
- A product always has its price and availability of now. "Back in stock" is said as something that happened on that date. If the product is sold out again, the entry says so.
- No entry links to a place to buy. It leads to the product page.
- Money, membership and behavior change neither order nor content.

### Scenarios

```gherkin
Feature: US-044 Favorite a product

  Scenario: US-044-AC01 Save and remove
    Given a signed-in consumer on the page of a shown product
    When they save it twice, also at the same moment
    Then it is in their favorites once, and one addition is counted
    And after removing it, the page offers to save it again

  Scenario: US-044-AC02 Guest
    When a guest presses the button
    Then nothing is saved, and after signing in they are on the same product page

  Scenario: US-044-AC03 Not shown
    When someone saves a product that is hidden or does not exist
    Then both get the same refusal, and nothing is saved or counted

  Scenario: US-044-AC04 Account deleted
    When the consumer deletes the account
    Then no favorite or follow of that account is left, and those of others and all totals stay

Feature: US-045 Follow a brand

  Scenario: US-045-AC01 Follow and unfollow
    When a signed-in consumer follows a shown brand twice
    Then it is followed once, and one addition is counted
    And it can be unfollowed on the shop page, the product page and in the list

  Scenario: US-045-AC02 Private
    Then no other consumer, brand or operator can read or change it, and no log or event holds it

  Scenario: US-045-AC03 Adding is paused
    Given consumer_accounts is paused
    Then adding a favorite or follow is refused, and the lists, the feed and removing still work

Feature: US-046 Own lists

  Scenario: US-046-AC01 Read and remove
    Then the consumer sees their own favorites and brands, newest first, and can remove each

  Scenario: US-046-AC02 Hidden
    Given a favorite or followed brand that stops being shown for any reason
    Then the next request shows only the date, the same sentence and the button to remove it
    And once it is shown again, its details are back

Feature: US-058 Updates and restock news

  Scenario: US-058-AC01 Write
    When the owner or staff with storefront.manage publishes an update
    Then followers have it in the feed at the next request
    But staff without that right, another brand and a brand that is not approved are refused

  Scenario: US-058-AC02 Edit and delete
    When an update is edited
    Then its text changes, and its date and place do not
    And after it is deleted, the next request does not have it

  Scenario: US-058-AC03 Limit
    When a brand writes a fourth update on one day, also after deleting one or at the same moment
    Then it is refused

  Scenario: US-058-AC04 Moderation
    When an operator hides an update
    Then the next feed does not have it, and the owner reads the reason
    And editing does not bring it back, but lifting the action does, at its original place

  Scenario: US-058-AC05 Genuine restock
    Given a product that was on sale and has had no available size for 24 hours
    When a size becomes available
    Then one piece of restock news is recorded with that moment
    But not after 23 hours, within 7 days of the last one, or for a product that was never on sale

Feature: US-059 Following feed

  Scenario: US-059-AC01 Read
    Then the consumer sees releases, restocks and updates of the last 90 days from brands they follow, newest first
    And older pages repeat and skip nothing while nothing changes

  Scenario: US-059-AC02 Unfollow
    When the consumer unfollows a brand
    Then the next request has nothing of it, and everything of the others

  Scenario: US-059-AC03 Facts of now
    Given a restock, after which the product was edited and sold out again
    Then the entry keeps its date, shows the product of now as sold out, and has no link to buy

  Scenario: US-059-AC04 Hidden
    When a product, update or brand stops being shown
    Then none of its entries or details are in the next request

  Scenario: US-059-AC05 Nothing to show
    Then a consumer who follows nobody, and one whose brands have no news, each read what they can do next
```

## 4. Technical completion

All items are stories, so the scenarios are the criteria. These also hold:

- The storefront pages work without JavaScript, by keyboard and at 390 px.
- With 10,000 products and a consumer who follows 200 brands, 95% of feed requests take less than 500 ms.

## 5. Solution design

Names of new types can change during implementation. Routes, fields, codes, tables, events and limits cannot without a spec revision.

### 5.1 Modules

| Module | Holds |
| --- | --- |
| `Engagement` (new, schema `engagement`) | Favorites, follows, updates, the feed |
| Catalogue | When a product is back in stock |
| Seller | Operator actions on updates |

No event carries a favorite, follow or feed entry, and no feed is stored for a consumer.

New contracts in `src/BuildingBlocks/Brands`:

| Contract | Implemented by | Answers |
| --- | --- | --- |
| `IDiscoverableProducts.FindCardsAsync(productIds)` | Catalogue, through `DiscoverableProducts` | The cards of those that are discoverable now |
| `IDiscoverableProducts.ListNewsAsync(brandIds, since, before, limit)` | The same | First publications and restocks of discoverable products of these brands, newest first, each with kind, ID, date and card |
| `IBrandUpdates.FindTextAsync(brandId, updateId)` | Engagement | The text of an update that is not deleted, or null |

- `DiscoveredProductCard` moves to BuildingBlocks and keeps its name, so the API types do not change.
- `DiscoverableProducts.ReadAsync` gets an optional set of brands, so that the feed does not read all of them.
- `DiscoverableBrand` and `BrandRestrictions` get `HiddenUpdates`.

### 5.2 Data

One migration in each of the three schemas. All are additions, and rolling back drops them.

| Table | Columns and keys |
| --- | --- |
| `engagement.favorites` | `consumer_id`, `product_id` (key together), `brand_id`, `created_at`. Index: `consumer_id`, `created_at`, `product_id`. |
| `engagement.follows` | `consumer_id`, `brand_id` (key together), `created_at` |
| `engagement.updates` | `id` (key), `brand_id`, `text` (500), `product_id` (nullable), `published_by`, `published_at`, `edited_at`, `deleted_at`, `version`. Index: `brand_id`, `published_at`, `id`. |
| `catalogue.restocks` | `id` (key), `brand_id`, `product_id`, `occurred_at`. References `products`. Index: `brand_id`, `occurred_at`, `id`. |
| `catalogue.products`, new columns | `on_sale` (boolean, default false), `off_sale_since` (nullable) |
| `seller.enforcement_actions`, new columns | `update_id`, `update_text`. Both set exactly when the target is `update`. The unique index of active actions includes `update_id`. |

- `engagement` has no foreign keys to other modules. It also has the usual outbox, receipt and audit mappings.
- The migration sets `on_sale` from the live values of each published version. A product that is sold out at that time gives no news the next time.
- A deleted update stays in the table for the daily limit and for operators' actions, and no route returns it.

### 5.3 Favorites and follows

- Adding: check that the product or brand is shown, ask `IActivityGate` for `ConsumerAccounts`, check the limit, then `INSERT … ON CONFLICT DO NOTHING`. Call `IMarketingCounts` only if a row was added, after the commit. A few rows over the limit by simultaneous requests do no harm.
- The product gives its brand. Never take the brand from the request.
- A brand is checked with `IActivityGate`, `IShopAddresses` and `IVerifiedBrands`, the same as on public pages.
- `ConsumerDeleted` is handled by `delete-consumer-saves`, which deletes the rows of both tables as `ConsumerDeletedHandler` in Reporting does. The existing delay of 10 seconds covers requests that were still adding.

### 5.4 Updates and operator actions

- Creating takes a PostgreSQL advisory lock for the brand, then counts the rows of this day in Bangkok, deleted ones too.
- Creating and editing ask the gate for `PublicPublishing` with the brand, `IVerifiedBrands` and `IShopAddresses`. A named product must be in `IPublishedProducts.FindAsync`. On an edit, a product that was named before can stay.
- Audit actions `update.published`, `update.changed` and `update.deleted`, with the update as target and never its text.
- Seller gets the target `update` with the kinds `warning` and `restriction`. `RecordEnforcement` reads the text through `IBrandUpdates` before its lock, as it does with a product title, and keeps a copy. So the owner still sees what the action was about after an edit.
- Owner emails need no change, because they name nothing.

### 5.5 Restock

`Product` in Catalogue gets one domain method without I/O. It takes whether the product is on sale, the time and the time of the last restock, and says whether this is a restock:

| Before | Now | Effect |
| --- | --- | --- |
| On sale | Not on sale | Set `off_sale_since` |
| Not on sale, with `off_sale_since` | On sale | Clear it. News if 24 hours have passed, and 7 days since the last. |
| Not on sale, without it | On sale | No news |
| Same as before | | Nothing |

- Call it in `ChangeOffers` and in `RecordPublicationAsync`, in the same transaction and under the lock on the draft that both hold. `DecideListing` must load the sizes with their live values first.
- Taking down, review and operator actions do not call it. They change whether a product is shown, not whether it is on sale.

### 5.6 Feed

1. Read the followed brands. Keep those from `IDiscoverableBrands` that `FindAllowedAsync` allows for `PublicPublishing`.
2. Ask `ListNewsAsync` for 21 entries after the cursor, and read 21 updates of those brands without the hidden and deleted ones.
3. Merge by date, then ID, both descending, and keep 20. The cursor is the last one kept, if there are more.
4. Find the cards of the products that updates name with `FindCardsAsync`.

An inactive brand is left out here. That hides no update, because a brand that wrote one in the last 90 days was signed in that day.

### 5.7 API

Under `/api/v1`. Bodies refuse unknown fields. Consumer routes use `RequireConsumer`, and no GET changes anything.

| Method and path | Access | Result |
| --- | --- | --- |
| `GET /consumer/saved/state?brandId=&productId=` | Consumer | `follows`, `isFavorite`. `productId` is optional. |
| `PUT`, `DELETE /consumer/favorites/{productId}` | Consumer | 204 |
| `PUT`, `DELETE /consumer/follows/{brandId}` | Consumer | 204 |
| `GET /consumer/favorites?page=` | Consumer | `items` of `productId`, `savedAt`, `card` or null; `total`, `page`, `pageCount` |
| `GET /consumer/follows?page=` | Consumer | `items` of `brandId`, `followedAt`, `brand` (`name`, `slug`, `hasPage`) or null; `total`, `page`, `pageCount` |
| `GET /consumer/feed?before=` | Consumer | `items` of `kind` (`release`, `restock`, `update`), `id`, `occurredAt`, `brandName`, `slug`, `card` or null, `text` or null, `isEdited`; `next` or null; `followsAny` |
| `GET /brand/updates?before=` | `storefront.manage` | `items` of `id`, `text`, `productId`, `productTitle`, `publishedAt`, `editedAt`, `isHidden`, `version`; `next`; `leftToday` |
| `POST /brand/updates` | `storefront.manage` | Body: `text`, `productId`. 201. |
| `PUT /brand/updates/{id}` | `storefront.manage` | Body: `version`, `text`, `productId`. 200. |
| `DELETE /brand/updates/{id}` | `storefront.manage` | 204 |
| `GET /admin/brands/{id}/updates?before=` | `enforcement.manage` | As for the brand, without `leftToday` |

- `hasPage` comes from `IPublicStorefronts.IsShownAsync`. Pages of 12 brands keep the number of queries small.
- `productTitle` is null if the product is not published now.
- `POST /admin/brands/{id}/enforcement` accepts `update` as `target` with `updateId`. Both enforcement answers get `updateId` and `updateText`.

| Code | Status | When |
| --- | --- | --- |
| `page_unknown` | 404 | Adding something that is not shown or does not exist |
| `saved_limit` | 409 | 500 favorites or 200 follows |
| `activity_unavailable` | 403 | §3, what stops |
| `update_text_invalid` | 400, field `text` | Empty, too long, or a null character |
| `update_product_invalid` | 400, field `productId` | Not a published product of the brand |
| `update_limit` | 409 | The fourth on one day |
| `update_changed` | 409 | Another version was seen |
| `update_unknown` | 404 | Unknown, deleted, or of another brand |
| `shop_address_required` | 409 | The brand has no address |
| `page_invalid`, `cursor_invalid` | 400 | Unusable `page` or `before` |

### 5.8 Storefront

Follow `DESIGN.md`. All copy is Thai.

```text
Product page   under the title      [บันทึกสินค้านี้] or [เลิกบันทึก]
               beside the brand     [ติดตามร้านนี้] or [เลิกติดตาม]
Shop page      above the shop's own design, in a narrow bar   [ติดตามร้านนี้] or [เลิกติดตาม]

/following            h1 ที่ติดตาม    links: ร้านที่ติดตาม, สินค้าที่บันทึก
  2 ม.ค. 2570   ร้านเชียงดาว · สินค้าใหม่       card with price
  1 ม.ค. 2570   ร้านเชียงดาว · กลับมามีขายเมื่อวันนี้  card, "ขายหมด" if it is now
  30 ธ.ค. 2569  ร้านอูจิ · ข่าวจากร้าน           text, card if it names a product
                                     [เก่ากว่านี้]
/following/brands     name → shop or product list, date, [เลิกติดตาม]
/favorites            cards, each with [เลิกบันทึก]
  not shown           "รายการนี้ไม่แสดงในตอนนี้" บันทึกเมื่อ 2 ม.ค. 2570 [เลิกบันทึก]
```

- **Buttons are forms** that post to route handlers through `answerForm`: `/favorites/save`, `/favorites/remove`, `/following/follow` and `/following/unfollow`. A hidden field names the page to return to, checked by `returnPath`.
- **State:** the product and shop pages ask `saved/state` only if the session cookie is present, at the same time as the rest. A 401 counts as a guest. If it fails otherwise, the buttons are absent and the page works.
- **Guests** see the same buttons as links to `/sign-in`, which already returns to the page before. If a session ended meanwhile, the route handler keeps the page in the return cookie and leads to `/sign-in?problem=session_ended`.
- A product whose sizes are all discontinued has no button to save it, only one to remove it.
- **Private pages:** `/following`, `/following/brands` and `/favorites` lead guests to `/sign-in` and back. Add them to `account-pages.ts`.
- **Menu:** while the session cookie is present, `SiteMenu` has `ที่ติดตาม` after `แบรนด์` instead of `วิธีชง`, so that the number of links stays the same. `/account` links to all three pages.
- **Messages** for `saved_limit` and for adding while accounts are paused are new. The present text of `activity_unavailable` speaks of other things.
- `/account/delete` and `/privacy` name favorites and follows, why they are stored, and how long.
- States: nothing saved, nobody followed, no news, hidden entry, sold out, long update, long names, last page, API failure.
- `favorites`, `following` and `feed` are reserved as shop addresses already.

### 5.9 Portals

Follow `DESIGN.md` "Back office".

```text
Brand   menu "ข่าวจากร้าน" for storefront.manage
        form: text with a counter, product (optional), hint about claims, [เผยแพร่ทันที]  "วันนี้เขียนได้อีก 2 ข่าว"
        list: date, text, product, "แก้ไขแล้ว", "ถูกซ่อน", [แก้ไข] [ลบ] → confirm
        home: an operator's action on an update shows its text
Admin   /brands/{id}/updates, linked from the brand page: list with [เพิ่มมาตรการ] for each
        actions on the brand page show the text of the update
```

- Reuse `listPublishedProducts` for the choice, and `RecordForm` and `HiddenNotice` with the new target.
- While a brand cannot write, the page says why and still lists and deletes.
- Typed text stays after an error. Leaving an unsaved form asks first, as elsewhere.

### 5.10 Rollout

Deploy the migrations, API and worker, then the web apps. Restocks while earlier code still runs are not recorded.

## 6. Security and limits

- Who saved or follows what exists only in `engagement` and, until the month closes, as a pair in `reporting.pairs`. Tests search every other table and the logs for the account ID.
- Every consumer query filters by the ID of the session. No route takes a consumer ID.
- Hidden and unknown get the same answer.
- There is no rate limit for adding and removing, so one consumer can raise the totals. [Issue 79 §7](issue-79.md) accepted that. Decide a limit with TSP-19.

## 7. Implementation Chunk Plan

One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | New `src/Modules/Engagement` with favorites, follows, state, both lists and `delete-consumer-saves`; `IDiscoverableProducts.FindCardsAsync`; API types. Add the module to `Origin.slnx`, the three hosts, the test hosts that list modules, and `alsoTest` in `tools/verify.mjs`: `Engagement` itself, and as a consumer of `Catalogue`, `Seller`, `Operations` and `Outbox`. | §§3 to Lists, 5.1 to 5.3, 5.7, 6; `ReportingModule.cs`, `ConsumerDeletedHandler.cs`, `DiscoverableProducts.cs`, `PublicStorefronts.cs`, `GetConsumerSession.cs`, `ConsumerTest.cs`, `EngagementPairTests.cs` | — | US-044, US-045, US-046 through the API | I for Engagement, Catalogue, Reporting and Identity, with `Smoke` and `Crash`; architecture tests; `api:check`, `api:compat` | A consumer saves, follows, lists and removes, and nothing is left after the account is deleted |
| C02 | Updates: table, brand and operator routes, `IBrandUpdates`; the target `update` in Seller and `HiddenUpdates`; API types | §§3 Brand updates, 5.1, 5.2, 5.4, 5.7; C01 code; `EnforcementAction.cs`, `RecordEnforcement.cs`, `Restrictions.cs`, `DiscoverableBrands.cs`, `StorefrontAccess.cs`, `EnforcementTests.cs` | C01 | US-058-AC01 to AC04 through the API, apart from the feed | U; I for Engagement and Seller, with `Smoke`; `api:check`, `api:compat` | A brand writes, edits and deletes within its limit, and an operator hides one update |
| C03 | Restock in Catalogue, `ListNewsAsync`, the feed; API types | §§3 Restock news, The feed, 5.5 to 5.7; C01 and C02 code; `ChangeOffers.cs`, `ListingReviews.cs`, `DecideListing.cs`, `ProductDraft.cs`, `ListNewReleases.cs`, `PageCursor.cs`, `LiveOfferTests.cs` | C02 | US-058-AC01 to AC05, US-059 through the API | U; I for Catalogue and Engagement, with `Smoke`; `api:check`, `api:compat` | The feed has exactly what followed brands did and what may be shown now |
| C04 | Storefront: buttons, route handlers, three pages, menu, account, deletion and privacy texts | §§3, 5.8; `ProductPage.tsx`, `ShopPage.tsx`, `consumer-actions.ts`, `load-consumer.ts`, `account-pages.ts`, `return-path.ts`, `SiteMenu.tsx`, `ProductGrid.tsx`, `NewReleasesPage.tsx`, `DESIGN.md` | C03 | Screens of US-044, US-045, US-046, US-059 | Lint, format, types, existing Vitest and build; M1, M2 | A guest signs in from a product page, saves, follows and reads the feed without JavaScript |
| C05 | Both portals; speed check; documents; final check | §§5.9, 8; `StorefrontPage.tsx` and `OwnerEnforcement.tsx` of `roaster-portal`, `EnforcementPanel.tsx` and `RecordForm.tsx` of `system-admin`, `published-products.ts` | C04 | Screens of US-058; recheck all | Lint, format, types, existing Vitest and build; M3 to M5; `node tools/verify.mjs` | Every criterion passes together |

Integration checkpoints follow C03 (the whole API) and C05 (everything). If M5 misses its target, C05 may add ordinary indexes in a migration without a spec revision. Anything else goes back to the project developer.

Documents in C05:

- **Core rules:** the Engagement module and where saved things may exist; ask `IDiscoverableProducts` from other modules; restock news comes only from the rule in §5.5, and everything that changes live availability calls it; updates are live at once and hidden through Seller; the repository summary.
- **TDD §§4.1, 5.5:** the feed reads the modules directly, without stored activity records or events. The restock rule.
- **BRD FEAT-11:** the limits that were open, and that updates need no review.
- **README** and **DESIGN.md:** the module, and the new pages as built.

## 8. Verification

The project developer confirmed two test seams on 2027-01-02. There are no new automated tests of pages. Existing ones change only where behavior changed.

| Seam | Catches | Misses |
| --- | --- | --- |
| I: HTTP API with PostgreSQL and the real worker, `tests/WebApi.IntegrationTests/Engagement`, and `Seller` for operator actions | Hidden things, privacy, duplicates, races, limits, paging, counting, deletion | Pages, forms and sign-in redirects |
| U: domain rules and validators, `tests/Modules.UnitTests/Catalogue` and `/Engagement` | The restock table at its edges, the text rule | Everything that needs the database |

| Criteria | Check |
| --- | --- |
| US-044-AC01, US-045-AC01 | I, with two requests at the same moment and `reporting.daily_counts` read by SQL. Buttons in M1. |
| US-044-AC02 | I for the 401, M1 for the way back |
| US-044-AC03, US-046-AC02, US-059-AC04 | I: end one condition at a time (activity, approval, brand hidden, product hidden, product taken down, inactive brand, update hidden or deleted) and compare list and feed |
| US-044-AC04 | I with the worker, and a second consumer whose rows stay |
| US-045-AC02 | I: a second consumer, and a search of all tables and logs for the account ID |
| US-045-AC03, US-046-AC01 | I |
| US-058-AC01 to AC04 | I, with four requests at the same moment for the limit |
| US-058-AC05 | U for 23 and 24 hours, 7 days and never on sale. I for each of the three ways, with `off_sale_since` moved by SQL. |
| US-059-AC01 to AC03 | I, with dates moved by SQL, equal dates, and two pages |
| US-059-AC05 | I for `followsAny`, M2 |

Write the happy path and the one or two cases that can really happen for each, not every combination.

By hand against AppHost with synthetic data and a production build of the storefront. Report each result with its steps in the session or PR.

| Check | Steps and expected result |
| --- | --- |
| M1 Buttons in C04 | At 390 px and desktop, by keyboard and without JavaScript: as a guest press both buttons on a product page, sign in with a simulated provider, return, save and follow. Repeat on a shop page. End the session in another browser and press again. Stop only `saved/state`: the page works without buttons. |
| M2 Pages in C04 | Every state in §5.8. Hide a saved product and a followed brand, and look at the lists and the feed. Sign out and go back: nothing private is shown. Run axe on the three pages. |
| M3 Portals in C05 | As owner and as staff with and without the right: write, meet the limit, edit, delete, name a product and take it down. As operator: hide and lift. Read the owner's home page and email. By keyboard and at 390 px. |
| M4 Journey in C05 | Follow a brand, publish a product, write an update, sell a product out, set `off_sale_since` back by SQL, make it available, sell it out again. The feed has all three with the right dates and states. Delete the account and look at the tables. |
| M5 Speed in C05 | §4, with a throwaway script outside the checkout and a database of its own (`--Postgres:KeepData=false`): about 10,000 products of 200 brands and 2,000 updates, one consumer who follows all, 200 requests by 10 readers. Report the machine, the 95th percentile and errors. Never drop a failed request. |

## 9. Decisions, approvals and risks

Decided on 2027-01-02, before this draft:

1. Updates are live at once, and operators can hide each one. This replaces "reviewed" in the earlier text of #58.
2. An update is text and, if wanted, one published product. No images.
3. Restock news is automatic: 24 hours without stock, and once in 7 days.
4. The favorite button is only on the product page.
5. 500 characters, 3 updates a day, editing keeps the date, and `storefront.manage` is the right that allows writing.
6. The feed covers 90 days, also from before following, and updates appear only there.
7. Tests use the API and unit seams. Pages and portals are checked by hand.
8. Issues #44, #45 and #58 are at source revision 2.

Approved with this spec:

9. At most 500 favorites and 200 follows for an account.
10. Adding stops while `consumer_accounts` is not allowed, as BRD §10.1 asks. Lists, the feed and removing go on.
11. After signing in, the consumer presses the button again. Nothing is saved by itself.
12. A new module `Engagement`, and no stored activity records, which changes TDD §5.5.
13. Operator actions on updates use the existing mechanism in Seller.
14. #79 and #171 become direct prerequisites of #44 and #45.

The project developer approved revision 1 on 2027-01-02, with decisions 9 to 14, chunks C01 to C05 and the verification. This covers synthetic data only.

Risks:

- Nobody checks an update before followers read it. VAL-59 (food claims) stays open and must be settled before real brands write.
- A brand can switch a product off for a day to get restock news once a week.
- A consumer cannot tell which favorite or brand is hidden, only when it was added.
- No automated test covers the buttons, sign-in redirects, pages or portals. Repeat M1 and M2 after changing them.
- A failed `consumer_deleted` shows in the list of failed work and must be replayed, or favorites and follows stay. A restored backup also still holds them.
- BRD-VAL-03, BRD-VAL-05, BRD-VAL-06, TVAL-05, TVAL-10 and TVAL-18 stay open for real data. BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this slice only. This slice authorizes no real activity.
