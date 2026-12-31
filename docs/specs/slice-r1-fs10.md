---
revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS10
stories:
  "20":
    story_revision: 3
    depends_on: ["84", "32", "33"]
    dependency_revisions: {"84": 1, "32": 1, "33": 1}
  "54":
    story_revision: 2
    depends_on: ["20"]
    dependency_revisions: {"20": 1}
  "55":
    story_revision: 2
    depends_on: ["54"]
    dependency_revisions: {"54": 1}
  "63":
    story_revision: 2
    depends_on: ["55"]
    dependency_revisions: {"55": 1}
---

# R1-FS10 — Inactive brands, live price and availability

## 1. Objective, scope and non-goals

A published product stays up until the brand takes it down. If nobody from a brand signs in for 90 days, the system hides all its products until someone from the brand says that the information is still current. A brand can change the price and availability of a published product without publishing a new version.

| Item | Included outcome |
| --- | --- |
| US-020 (#20) | A product counts as shown only while every independent condition holds, now including an active brand |
| US-054 (#54) | After its products were hidden for inactivity, a brand brings them all back with one confirmation |
| US-055 (#55) | The owner is warned before the products are hidden and told when they are. Operators see which brands are inactive. |
| US-063 (#63) | A brand changes the live price and availability of the published version |

Not included:

- Confirming single products, due dates for each product, and bulk confirmation. The rule for the whole brand replaces them.
- Public pages, purchase links and prices on storefront cards (R1-FS12).
- Hiding the storefront, brand profile or channels for inactivity. A storefront stays without its products.
- Stock quantities, scheduled prices, promotions and a price history screen.
- An operator action that brings products back, and a queue of inactive brands (R1-FS18).

Everything is L0: Development and test hosts, synthetic data.

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| US-020 | FEAT-03; BRD-PD02/07/08; SR-PD01/02; BR-R1-01/12/13 |
| US-054 | FEAT-03; BRD-PD08; SR-PD02; BR-R1-13 |
| US-055 | FEAT-03/14; BRD-PD08; SR-PD02; BR-R1-13 |
| US-063 | FEAT-03; BRD-PD07/08; SR-PD01; BR-R1-03/12/13; TDD 1.3 §4.3 |

The decision of 2026-12-31 in §8 changes BRD-PD08, BR-R1-13 and SR-PD02. The stories take the revisions in the header. See the [replan](../plans/release-1.md#r1-fs10-replan-2026-12-31).

GitHub `avalist/origin` #117 is the parent of #20, #54, #55 and #63. External prerequisites are #32, #33 and #84 at R1-FS09 revision 1, all closed and on `main`.

Internal order: US-020 → US-054 → US-055 → US-063.

## 3. Business rules and acceptance

### Inactive brands

- A brand is active on each day, in Bangkok time, on which its owner or a staff member uses the brand portal signed in. A session lasts at most 8 hours, so this needs a sign-in.
- After 90 full days without such a day, the brand is inactive and all its products are hidden. If the last active day is 1 January, days 2 to 91 are the 90 days, and the products are hidden from day 92.
- Being hidden follows from the date on every read. It never waits for a job or an email.
- A brand that nobody has joined yet is not inactive.
- Signing in alone does not end inactivity. The owner, or staff with `products.manage`, confirms once that prices, availability and details are still current. All products then return that still meet every other condition.
- Confirming never publishes a version, passes a review, or lifts an action of an operator.
- The two periods, 90 days and 14 days, are settings.

### Warnings

- The owner gets an email on the 76th day without activity, 14 days before the limit, and another when the products are hidden. A brand without a published product on the 76th day gets neither.
- The emails say only that there is news about the brand, and ask the owner to sign in.
- A failed or late email changes nothing about what is shown.

### Live price and availability

- Each variant of a published version has a live price and a live availability. They start as the version has them.
- The owner and staff with `products.manage` change them for the latest version while it is `published`. The change takes effect at once and needs no review.
- Nothing else can change without a new version: not the weight, format or grind, and no variant can be added or removed.
- Live values belong to one version. A new version starts with its own values.
- Prices follow the rules of the draft: more than 0 baht, with at most two decimals. Availability is one of the four existing values.
- The draft follows. If a variant in the draft still had the old live value, it takes the new one. If the draft already had another value, that one stays and goes live with the next publication. Price and availability are compared separately.
- A change of price or availability is not a confirmation, and works while an operator hides the product, which stays hidden.

### When a product counts as shown

All of these must hold at the moment of the request: the latest version is `published`, the brand's approval covers the category, the brand is active, and no operator action hides the brand or the product. Public routes also ask the activity gate. Each condition stands alone, so restoring one never restores another.

### Scenarios

```gherkin
Feature: US-020 What publishing means

  Scenario: US-020-AC01 Every condition holds
    Given a published product of an active, approved brand without restrictions
    Then other modules and the public image route find it
    When any one condition ends
    Then the next request does not find it, and an image address that worked gives the same 404 as an unknown one

  Scenario: US-020-AC02 One condition never restores another
    Given a product that an operator hides, of a brand that is inactive
    When the brand confirms that its information is current
    Then that product stays hidden and the brand's other products return

  Scenario: US-020-AC03 Unpublished stays down
    Given an inactive brand that unpublished one of its products
    When the brand confirms
    Then the unpublished product stays down, and no earlier version or draft appears

Feature: US-054 Bring products back

  Scenario: US-054-AC01 Confirm
    Given a brand whose products are hidden for inactivity
    When someone with products.manage confirms that the information is current
    Then all products that meet the other conditions are shown at once, and the confirmation is audited

  Scenario: US-054-AC02 Signing in is not enough
    When someone signs in to an inactive brand and does not confirm
    Then its products stay hidden, and every portal page about products says why

  Scenario: US-054-AC03 Only the right people
    When staff without products.manage, an operator or another brand tries to confirm
    Then it is refused and nothing changes

Feature: US-055 Hide the products of inactive brands

  Scenario: US-055-AC01 Hide after the limit
    Given a brand whose last active day is 91 days ago
    When the worker is stopped
    Then none of its products is shown, and its profile, channels and storefront still are
    And a brand whose last active day is 90 days ago keeps its products

  Scenario: US-055-AC02 Warn and tell
    Given a brand with a published product and no activity
    Then its owner gets one email 14 days before the limit and one when the products are hidden

  Scenario: US-055-AC03 Activity in time
    When anyone from the brand signs in before the limit
    Then nothing is hidden, and no email from the earlier period is sent

  Scenario: US-055-AC04 Operators can see it
    When an operator opens the brand list or a brand
    Then they see its last active day and whether it is inactive

Feature: US-063 Change live price and availability

  Scenario: US-063-AC01 Change
    Given a published version
    When someone with products.manage changes a price and an availability
    Then the live values change at once, the published version keeps its own, and the change is audited with old and new values

  Scenario: US-063-AC02 Only the version they saw
    When the version was replaced, went to review or was taken down, or someone else changed the live values first
    Then the change is refused and nothing is saved

  Scenario: US-063-AC03 Nothing else gets through
    When a request adds, leaves out or repeats a variant, names another field, or has an invalid price or availability
    Then it is refused and nothing is saved

  Scenario: US-063-AC04 The draft follows
    Given a draft with one variant at the live price and another with a new price waiting
    When both live prices change
    Then the first takes the new live price and the second keeps its waiting price
    And a draft that matched the version before still matches it

  Scenario: US-063-AC05 No side effects
    When the brand changes a live price of a product that an operator hides
    Then the live price changes and the product stays hidden
```

## 4. Solution design

Names of new types can change during implementation. Routes, columns, codes and events cannot without a spec revision.

### 4.1 Inactivity, in Seller

One migration adds `last_active_on`, a nullable `date`, to `seller.brands`. Existing brands get null and start counting at their next sign-in. Rolling back drops the column.

- The rule is a domain type without I/O in `src/Modules/Seller/Domain`: it takes the last active day, the time and the settings, uses UTC+7, and says whether the brand is inactive and when the warning and the limit fall. A brand is inactive when today minus `last_active_on` is more than the limit.
- Settings: section `BrandInactivity` with `HideAfterDays` (90) and `WarnDaysBefore` (14), defaults in the options class. Both must be positive and the warning shorter than the limit. Validate at start in the API and the worker.
- `BrandContext.FindAsync` records activity, because every brand request passes it, also `GET /brand/access`. It reads `last_active_on` with the membership. If the day is not today and the brand is not inactive, one conditional `UPDATE` sets today. The condition is repeated in its `WHERE`, so that only one of several requests wins and an inactive brand is never changed.
- The request that wins appends the check event below in the same transaction. Nothing is written on the other requests of that day. This does not change `brands.version`.

`IRestrictions` stays the only question that other modules ask:

```csharp
record BrandRestrictions(bool HidesStorefront, bool HidesAllProducts, IReadOnlySet<Guid> HiddenProducts);
```

- `Restrictions.FindAsync` sets `HidesAllProducts` from the date. `PublishedProducts.PublishedAsync` then returns nothing. The public image route, storefront preview, publishing and choices follow without changes.
- `HiddenProducts` and `isRestricted` keep meaning an operator's action. Change the comments that say "by an operator" where `HidesAllProducts` makes them wrong.
- While a brand is inactive, a storefront that names products cannot be published, as with a product in review. The portal explains it.

### 4.2 Emails

| Event | Raised | Effect |
| --- | --- | --- |
| `seller.brand_inactivity_check.v1` | With each recorded active day, delayed with `notBefore` to the start of the warning day. Holds the brand ID, the active day and the step, `warn` or `hide`. | Handled in Seller |
| `seller.brand_inactive.v1` | By that handler. Holds the brand ID, with version 1 for the warning and 2 when hidden. | Owner email |

- The handler does nothing if `last_active_on` is no longer the day in the event. Otherwise, at `warn`, it asks `IPublishedProducts` for one product. If there is one, it raises the email event and appends the `hide` step for the first inactive day. At `hide` it raises the email event.
- `ReviewDecidedHandler` handles `seller.brand_inactive.v1` with a new `OwnerTemplates` text, `inactivity_news`.
- An active brand leaves one waiting event for each day of the last 76. That is acceptable for the pilot and needs no scheduler.
- A changed setting applies to emails from the next active day, and to hiding at once.

### 4.3 Live values, in Catalogue

One migration in schema `catalogue`:

- New table `revision_offers`: `brand_id`, `product_id`, `revision_id`, `variant_id` as key, with a foreign key to `revision_variants`, then `satang` and `availability`. A row exists only after a change. Without one, the values of `revision_variants` count.
- `listing_revisions.offers_version`, an integer that starts at 1 and goes up with each change. It is separate from `version`, so that a price change never makes an operator's decision fail.
- `revision_variants` stays unchangeable. Rolling back drops the table and the column.

The use case is a new folder `Features/ChangeOffers`:

1. Lock the draft with `ProductAccess.FindEditableAsync`. It checks the brand, approval, category and gate, and makes this wait for publishing, reviewing and unpublishing.
2. Refuse unless the revision is the latest, is `published` and has the `offersVersion` that the person saw.
3. Require every variant of the version exactly once.
4. Save the changed values, and carry them into the draft by the rule in §3. If the draft changes, it advances its version. If the version held the draft as it was before, set the version's `DraftVersion` to the new number, so that `CanPublish` stays false.
5. If nothing differs, save nothing and answer as after a change.

Everything commits together. The rules for whole sets and for the draft are domain methods without I/O.

### 4.4 API

Under `/api/v1`. Bodies refuse unknown fields.

| Method and path | Access | Result |
| --- | --- | --- |
| `POST /brand/activity/confirm` | `products.manage` | 204. No body. Sets today if the brand is inactive, and otherwise changes nothing. |
| `PUT /brand/products/{id}/revisions/{revisionId}/offers` | `products.manage` | Body: `offersVersion`, `variants` of `id`, `priceThb`, `availability`. 200 with `offersVersion` and the live variants. |

Changed answers, all of them additions:

- `GET /brand/access`: `brand.isInactive`.
- `BrandResponse` and `BrandDetailResponse` for operators: `lastActiveOn`, null if never, and `isInactive`.
- The content of a version, for the brand and for operators: `offersVersion`, and `livePriceThb` and `liveAvailability` on each variant. The existing two fields stay what was published.
- `ProductSummary.availability` comes from the live values while the latest version is `published`, and otherwise from the draft as today.

Rules:

- Confirming asks neither for onboarding nor for the brand's approval. It locks the brand with `LockBrandAsync`.
- Error codes: `listing_changed` (409) if the version is not the latest or `offersVersion` differs, `listing_not_published` (409), `listing_unknown` (404), `offers_invalid` (400) for a wrong set of variants, and the existing `price_invalid` and `availability_invalid`.
- Audit: `brand.activity_confirmed` with the brand as target, and one `listing.offer_changed` for each changed variant, with the version as target and `variant`, `price` and `availability` in the changes. This is the price history.

### 4.5 Portals

Follow `DESIGN.md` "Back office". All copy is Thai, and every status is a word.

```text
Brand
  Home, products, product and storefront pages, while the brand is inactive
    line: products are hidden because nobody signed in for a long time
    [ข้อมูลยังเป็นปัจจุบัน แสดงสินค้าอีกครั้ง]  → confirm → notice
    staff without products.manage see the line without the button
  Product page, new part "ราคาและสถานะขายที่แสดงอยู่", only while published
    table: weight, format, grind, price, availability   [บันทึกและแสดงทันที]
    says that it takes effect at once, and that other changes need a new version

Admin
  Brand list and brand page   last active day, and "ไม่เคลื่อนไหว" while inactive
  Product page                live price and availability beside the published ones, where they differ
```

- The confirmation dialog asks the person to check prices and availability first, and links to the product list.
- After a live change, the draft form loads the new draft. If the form has unsaved edits, save them first, as publishing does.
- Replace the sentence in `labels.ts` that tells the brand to publish a new version when the price changes.
- Cover loading, error, lost access and conflict. Typed values stay after a conflict. Everything works by keyboard and at 390 px.

### 4.6 What later slices rely on

- R1-FS12 reads the live values together with the exact version, shows no purchase link unless a variant is `available`, and adds what it needs to `IPublishedProducts`. It also decides card prices.
- R1-FS13 and R1-FS16 ask `IPublishedProducts` on every request. Inactivity needs no event and no index update to take effect, so a search index must never decide it.
- R1-FS16 can use `listing.offer_changed` only as history. It defines its own restock event.

## 5. Security and limits

- Only the server sets the active day, and only from an admitted brand session. Operators' sessions never count.
- The email and the events hold no personal data. The owner's address is looked up just before sending.
- `HidesAllProducts` is read on every request and never cached.
- Live values are read in the same query as the version, so that a price is never combined with another version.

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | Inactivity: column, rule, settings, recording, `IRestrictions`, confirm route, both events, email, operator and access fields, API types | §§3 Inactive brands, Warnings; 4.1, 4.2, 4.4; `BrandContext.cs`, `Restrictions.cs`, `PublishedProducts.cs`, `RecordEnforcement.cs`, `ReviewDecidedHandler.cs`, `EnforcementTests.cs` | — | US-020, US-054, US-055 through the API | U; I for Seller, Catalogue, Content and Notification, with `Smoke` for the migration and `Crash`; `api:check` | Products of an inactive brand disappear without a worker, one confirmation brings them back, and both emails are sent |
| C02 | Live values: table, use case, draft rule, answers, API types | §§3 Live price, 4.3, 4.4; `ListingRevision.cs`, `ListingMapping.cs`, `EditProduct.cs`, `ListingContent.cs`, `ListProducts.cs`, `ListingTests.cs` | C01 | US-063 through the API | U; I for Catalogue, with `Smoke` for the migration; `api:check` | A price changes live without a new version, and the next publication never brings an old price back unseen |
| C03 | Both portals, then README, `docs/core-rules.md` and `DESIGN.md` where needed, final check | §4.5; `ProductPage.tsx`, `StatusPanel.tsx`, `HiddenNotice.tsx`, `access.ts`, `HomePage.tsx`; `BrandPage.tsx`, `BrandsPage.tsx`, `ContentPanels.tsx` of `system-admin` | C02 | Screens for all; recheck all | Lint, format, types, Vitest and build for both portals; manual check in §7; `node tools/verify.mjs` | Every criterion passes together |

In C03, `docs/core-rules.md` gets the inactivity rule, `HidesAllProducts`, and the rule that live price and availability are the only public facts outside a version.

## 7. Verification

Confirmed test seams, both existing:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain types and validators, `tests/Modules.UnitTests/Seller` and `/Catalogue` | The day count at its edges, whole sets of variants, the draft rule | Anything that needs the database |
| I: HTTP API with PostgreSQL, `tests/WebApi.IntegrationTests` | Recording, hiding across modules, access, races, waiting events, audit | Page behavior, mail delivery |

| Criteria | Check |
| --- | --- |
| US-020-AC01 to AC03 | I. Existing tests cover review, approval and operator actions, so add only inactivity and its combinations. |
| US-054-AC01 to AC03 | I. AC02's screens by hand. |
| US-055-AC01 | U for days 90 and 91, and I with `last_active_on` set by SQL and no worker |
| US-055-AC02, AC03 | I, with the in-process worker from `ReviewNoticeTests` and due times moved by SQL, as `ImageTests` does |
| US-055-AC04 | I |
| US-063-AC01 to AC05 | I, plus U for sets and the draft rule. AC02 sends two changes at once. |

No new portal tests are planned. Existing ones change only where behavior changed.

Manual check in C03, with AppHost running, by mouse and keyboard, at desktop width and 390 px: change a live price with and without unsaved draft edits, publish again, let a second window hold an old value, set the last active day back by SQL, see the products leave the storefront preview, sign in as staff and as owner, confirm, and read the operator's screens and both emails in Mailpit.

## 8. Decisions, approvals and risks

Decided by the project developer on 2026-12-31, with the founder's agreement:

1. A published product stays up until the brand takes it down. There is no confirmation for each product and no 30 or 60 day limit.
2. A brand without a sign-in for 90 days has all its products hidden.
3. One confirmation by someone who manages products brings them back. Signing in alone does not.
4. The owner gets an email 14 days before and one when the products are hidden.
5. The draft follows a live change and keeps values that were waiting.
6. Card prices wait for R1-FS12.

The project developer approved the rules, design, chunk plan, seams and replan on 2026-12-31. They settle the freshness part of BRD-VAL-03 and VAL-64 for synthetic data in this slice only. No real activity is authorized.

Risks:

- A brand that signs in often can still show an old price or an item that is sold out, and nothing asks it to check. Consumers see that only on the brand's own channel. Review this before real listings (BRD-VAL-03).
- Any staff member's sign-in keeps the brand active, also if they never look at products.
- A brand that joins and returns after 90 days without ever publishing must confirm once too.
- A pause of brand onboarding stops live changes. Unpublishing still works.
- Nobody reviews a changed price, and a wrong one is live at once.
- BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this slice only.
