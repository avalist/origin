---
revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R2-FS01
stories:
  "153":
    kind: technical
    story_revision: 2
    depends_on: ["85", "70"]
    dependency_revisions: {"85": 4, "70": 2}
  "154":
    story_revision: 2
    depends_on: ["153", "20", "23"]
    dependency_revisions: {"153": 1, "20": 1, "23": 1}
  "155":
    story_revision: 2
    depends_on: ["154", "76"]
    dependency_revisions: {"154": 1, "76": 4}
  "156":
    story_revision: 2
    depends_on: ["155"]
    dependency_revisions: {"155": 1}
---

# R2-FS01 — Campaign requests and approval

## 1. Objective, scope and non-goals

A brand owner asks for a campaign on the home page, and an operator decides. Approved campaigns later share each place by random turns, so no day is reserved or full. Nothing is shown to visitors yet.

| Item | Included outcome |
| --- | --- |
| TF-25 (#153) | A module for campaigns, an activity that keeps them off, and proof that simultaneous requests keep the rules |
| US-064 (#154) | The owner prepares a request, sees how many campaigns share the days, and sends it |
| US-065 (#155) | The operator sees a real preview and approves, returns or refuses |
| US-066 (#156) | The owner takes a request back to change it, or cancels it |

Not included:

- Showing campaigns and picking them at random, stopping them, and removing the made-up ones from the home page (R2-FS02).
- Seasonal collections (R2-FS03) and results (R2-FS04).
- Prices, payment, membership, staff access, new image uploads, waiting lists, automatic approval, refunds.

Everything is L0: Development and test hosts, synthetic data.

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| TF-25 | FEAT-18; AP-D04, CSP-CAM; [Architecture 0.6 §6.1](../ARCHITECTURE.md) |
| US-064 to US-066 | FEAT-18; PD-09, PD-15, PD-16, PD-22; MKT-R01 to MKT-R05, MKT-R11; [campaign stories](../plans/release-2-business-stories.md) |

- GitHub [#163](https://github.com/avalist/origin/issues/163) is the parent of #153 to #156. It was checked on 2027-01-01 and matches the registry.
- External prerequisites #20, #23, #70, #76 and #85 are closed, and their contracts are on `main`.
- All four take source revision 2 for the decisions in §8. The issues on GitHub carry the same text.
- CSP-CAM does not apply, because places are not limited.

Internal order: TF-25 → US-064 → US-065 → US-066.

## 3. Business rules and acceptance

### What an owner can ask for

| Type | Content | Period | Shares its place with |
| --- | --- | --- | --- |
| Product Launch | 1 product | 7 days, fixed | Launches that start on the same day |
| Featured Product | 1 product | 7 or 14 days | Products with the same main taste, on each day |
| Brand Spotlight | 1 or 2 products, 1 image, a text of 20 to 200 characters in one paragraph | 7 or 14 days | All spotlights, on each day |

- The owner picks a type, a period and a start day. The last day follows from them.
- All days are calendar days in Bangkok. The first day is tomorrow at the earliest. The last day is at most 60 days after today. The 60 days are a setting.
- A product can be chosen while visitors can see it in lists: it is published, the brand is approved and may publish, nobody hides it, and not every size is discontinued.
- The image is one that the published storefront shows, except the logo.
- The type of a request cannot change after it is created. A brand has at most 10 requests that were never sent.

### States

| State | Meaning | The owner can |
| --- | --- | --- |
| `draft` | Never sent. It can be unfinished. | change, send, delete |
| `submitted` | Waits for an operator | take back, cancel |
| `returned` | An operator asks for a correction | change, send, cancel |
| `taken_back` | The owner took it back to change it | change, send, cancel |
| `approved` | Will be shown on its days, by turns | take back before the first day, cancel until the last day ends |
| `refused`, `cancelled` | Over for good | read |

Whether an approved campaign is upcoming, running or ended follows from the date on every read. It is never stored.

### How many at once

- A brand has at most 3 campaigns that are `submitted`, or `approved` and not over. The limit is checked each time a request is sent.
- `returned`, `taken_back`, `refused`, `cancelled` and ended ones do not count. There is no limit for each month.
- A waiting request whose first day has come still counts until it is decided, taken back or cancelled.

### Sharing a place

- R2-FS02 picks anew each time the home page is opened: a brand at random, then one of its campaigns for that place. A brand with several campaigns gains nothing.
- The number of sharing campaigns is the highest number of other approved campaigns in the same place on any one of the days. A launch counts those that start on the same day.
- The owner sees this number in the form and the operator sees it on the request. The owner never sees which brands they are. The portal says that how often a campaign is shown is not promised.

### Deciding

- An operator approves, returns with a reason, or refuses with a reason. A reason has 10 to 1,000 characters, and the owner reads it.
- Approval counts for exactly what the operator saw: the content of the request and the version of each product. If either changed, the operator must look again.
- Approval checks everything once more: the days, the brand, the products and the image. Of two decisions at the same moment, only the first counts.
- The owner gets an email that says only that there is news. All earlier decisions and reasons stay visible on the request.

### Taking back and cancelling

- Taking back an approved campaign ends its approval at once, before any change is made. The portal warns about this first.
- A cancelled campaign stops counting at once. Its approved days and the day it was cancelled stay on record.
- A request that is refused or cancelled never opens again.

### While campaigns are switched off

Saving, sending and approving stop. Reading, deleting a draft, taking back, cancelling, returning and refusing still work, so that a pause never traps a brand.

### Scenarios

```gherkin
Feature: US-064 Owner requests a campaign

  Scenario: US-064-AC01 Prepare and send
    Given an owner of an approved brand with published products
    When they save an unfinished Featured Product, complete it and send it
    Then it waits for an operator

  Scenario: US-064-AC02 Only what can be shown
    When a request names a product or image of another brand, or one that visitors cannot see now
    Then saving and sending are refused
    And a draft whose product was hidden after saving cannot be sent

  Scenario: US-064-AC03 Days
    When the first day is today or earlier, the last day is more than 60 days away, or the period is not offered for the type
    Then it is refused, and the form names the field

  Scenario: US-064-AC04 Sharing
    Given approved campaigns of other brands
    When the owner chooses a type, product, period and start day
    Then the form says how many campaigns share the place on those days, without naming any brand
    And that how often it is shown is not promised

  Scenario: US-064-AC05 At most three
    Given a brand with 3 campaigns that wait or are approved and not over
    When the owner sends another one, also two at the same moment
    Then no more than 3 ever count, and the portal says why
    But after one is refused, returned, taken back, cancelled or over, another can be sent

  Scenario: US-064-AC06 Only the owner
    When staff with every right, or the owner of another brand, tries to read, change or send the request
    Then staff are denied, and the other owner gets the answer for an unknown request

Feature: US-065 Operator decides

  Scenario: US-065-AC01 See what waits
    When an operator opens the waiting requests
    Then the oldest is first, and each shows a preview with the label สปอนเซอร์ as visitors will see it

  Scenario: US-065-AC02 Approve
    When the operator approves a request that still holds
    Then it is approved for its days, the owner gets an email, and the audit record says who and when

  Scenario: US-065-AC03 Sharing and deciding at once
    Given two requests for the same place and days
    When the operator approves both
    Then both are approved, and the page of each says how many others share the days
    But when two operators decide one request at the same moment, only the first decision counts

  Scenario: US-065-AC04 No longer allowed
    Given a waiting request whose product or brand was hidden, or whose first day has come
    When the operator approves it
    Then nothing is approved, and the operator sees why
    And the operator can still return or refuse it

  Scenario: US-065-AC05 Exactly what was seen
    When the owner changed the request, or published a new version of a product, after the operator opened it
    Then the approval is refused and the page shows the current content

  Scenario: US-065-AC06 Return or refuse
    When the operator returns or refuses with a reason
    Then the owner reads the reason in the portal, and the audit record holds who, when and why
    And without a reason it is refused

Feature: US-066 Owner corrects or cancels

  Scenario: US-066-AC01 Correct
    Given a returned request
    When the owner changes it and sends it again
    Then it waits again, and the earlier reason stays visible to both

  Scenario: US-066-AC02 Take back
    Given an approved campaign that starts tomorrow or later
    When the owner confirms the warning
    Then it is no longer approved, and it needs a new approval
    And a waiting request can be taken back the same way

  Scenario: US-066-AC03 Already started
    Given an approved campaign on one of its days
    When the owner takes it back
    Then it is refused
    When the owner cancels it
    Then it is cancelled at once and no longer counts

  Scenario: US-066-AC04 Over for good
    Given a refused or cancelled request
    When the owner changes, sends or takes it back, or the operator decides it
    Then it is refused
```

## 4. Technical completion (TF-25)

- **TF-25-TC01** The new module passes every architecture rule. The rule on forbidden modules no longer names campaigns and still forbids commerce, membership, cart, checkout, order and payment.
- **TF-25-TC02** The activity `campaigns` is off until an approval is recorded, and can be approved and paused for everything or for one brand. While it is off, saving, sending and approving answer `activity_unavailable`, and everything else in §3 works. R2-FS02 adds the same question to showing.
- **TF-25-TC03** Against PostgreSQL, requests of one brand sent at the same moment never pass the limit of 3, and do not deadlock.
- **TF-25-TC04** Against PostgreSQL, of two decisions on one request at the same moment, exactly one is stored, with one audit record and one event. A refused approval leaves none of them.

## 5. Solution design

Names of new types can change during implementation. Routes, columns, codes and events cannot without a spec revision.

### 5.1 Module and activity

- New project `src/Modules/Campaigns`, namespace `Origin.Modules.Campaigns`, schema `campaigns`. The name is plural so that the type `Campaign` does not clash with its namespace. The layout follows `Content`, and endpoints exist only in Development, as there.
- Register it wherever `ReportingModule` is registered: `Origin.slnx`, `WebApi`, `BackgroundJobs`, `MigrationService`, the test worker, `DatabaseFixture` and the other test hosts. Add it to `alsoTest` in `tools/verify.mjs`: `Campaigns: ['Notification']`, and `Campaigns` under `Catalogue`, `Content`, `Operations` and `Seller`.
- `Activity.Campaigns = new("campaigns", hasBrandScope: true)`. Thai name `แคมเปญ` in `NoticeTemplates` and `stage-controls/labels.ts`. Correct the comment on `Activity` that calls a campaign unknown. `StageControlTests` uses the unknown code `campaign`; give it a name that no activity will have.
- New permission `campaign.decide` for everything that operators do here.
- Settings: section `Campaigns` with `BookingDays` (60), which must be at least 15, and `OpenLimit` (3), which must be positive. Periods and text limits are constants in the domain.

### 5.2 Data

One migration in schema `campaigns`. Every key starts with the brand ID.

| Table | Columns |
| --- | --- |
| `campaigns` | `brand_id`, `id` (key); `type`, `status`, `version` (concurrency token); `text`, `image_id`, `image_alt`, `first_day`, `days`, all nullable; `first_sent_at`, `sent_at`, `ended_at`, nullable; `created_at`, `updated_at` |
| `campaign_products` | `brand_id`, `campaign_id`, `product_id` (key); `position`; `revision_id`, `category`, `taste`, null unless approved |
| `decisions` | `brand_id`, `id` (key); `campaign_id`, `campaign_version`, `decision`, `reason`, `decided_by`, `decided_at`. Append only: the migration revokes update and delete from `business_app`. |

- Check constraints limit `type` (`product_launch`, `featured_product`, `brand_spotlight`) and `status`. An index on `status`, `first_day` serves the queue, the sharing numbers and R2-FS02.
- A place is not stored. It follows from the type and, for a Featured Product, the approved `taste`.
- A later price by category and period can use `type`, `days`, and the `category` of each approved product. Nothing about money is stored.
- Rolling back drops the schema. No other module's tables change.

### 5.3 What can be shown now

One class answers this for choosing, sending, approving and the operator's page, and R2-FS02 reuses it. It asks in this order and caches nothing:

1. `IActivityGate` for `public_publishing` and the brand, then `IShopAddresses.FindSlugAsync` and `IVerifiedBrands`.
2. `IPublishedProducts.FindAsync` for the version, category, taste and cover, and `FindCardsAsync`, which leaves out products whose sizes are all discontinued. A product must be in both and have a cover.
3. `IPublicStorefronts` for the image of a spotlight.

Extend `IPublicStorefronts`, implemented by `PublicStorefronts` in Content:

```csharp
sealed record PublicStorefrontImage(Guid Id, string Alt);
sealed record PublicStorefrontImageContent(Stream Content, string ContentType);

/// Images in the blocks and the banner that visitors can see now. Empty if the storefront is not shown.
Task<IReadOnlyList<PublicStorefrontImage>> ListImagesAsync(Guid brandId, CancellationToken cancellationToken);

/// Fails with image_unknown for every image that ListImagesAsync leaves out.
Task<Result<PublicStorefrontImageContent>> OpenImageAsync(Guid brandId, Guid imageId, CancellationToken cancellationToken);
```

Its bytes never change for an ID, so the ID is enough to fix what was approved. `image_alt` is copied from the storefront when the request is sent.

### 5.4 Changes and locks

The rules in §3 are methods of the domain type `Campaign` without I/O: content, days, periods, transitions, and whether it counts towards the limit. Handlers load, ask, call and save.

- Every change locks the campaign row with `FOR UPDATE` first, and compares `version`. Each change raises `version`, also saving content.
- **Send** asks the gate and checks everything in §5.3 and the days. Instead of one row it locks all rows of the brand in the order of their IDs, then counts. So of several requests sent at once, each sees the ones before it.
- **Approve**, in one transaction after the gate and the reads of §5.3:
  1. Lock the row. Refuse unless it is `submitted`, has the version that the operator saw, and each product still has the `revisionId` that the operator saw.
  2. Check the days and §5.3.
  3. Store the version, category and taste of each product, the decision, the audit record and the event, then commit.
- **Take back** clears what approval stored on its products. Before the first day only.
- **Cancel** sets `ended_at` and keeps what approval stored.
- Another module can hide a product just after the check. That is accepted, because R2-FS02 asks again on every request.

### 5.5 API

Under `/api/v1`. Bodies refuse unknown fields. The brand routes need the owner (`RequireBrandOwner`), and the operator routes need `campaign.decide`.

| Method and path | Result |
| --- | --- |
| `GET /brand/campaigns` | All requests, newest first, without pages |
| `GET /brand/campaigns/options` | `isOpen`, `types` with their `periods`, `firstDay`, `lastDay`, `products`, `images`, `shared` as `{ type, taste, day, count }` for every day with approved campaigns of other brands, `openCount` and `openLimit` |
| `POST /brand/campaigns` | Body: `type` and the content below. 201 with the request. |
| `GET /brand/campaigns/{id}` | Content, state, `phase` (`upcoming`, `running`, `ended` or null), decisions with reasons and times, and never who decided |
| `PUT /brand/campaigns/{id}` | Body: `version`, `productIds`, `text`, `imageId`, `firstDay`, `days`. 200 with the request. |
| `DELETE /brand/campaigns/{id}?version=` | 204, only for `draft` |
| `POST /brand/campaigns/{id}/send`, `/take-back`, `/cancel` | Body: `version`. 200 with the request. |
| `GET /brand/campaigns/images/{imageId}` | An image that can be chosen now. Covers use the existing `/brand/storefront/products/{productId}/cover`. |
| `GET /admin/campaigns?filter=&cursor=&limit=` | `submitted`, oldest sent first (default), or `approved`, newest sent first |
| `GET /admin/brands/{brandId}/campaigns/{id}` | Content, products with `revisionId`, brand facts for the preview, decisions, `sharing` and `problems` |
| `POST /admin/brands/{brandId}/campaigns/{id}/decide` | Body: `version`, `decision` (`approved`, `returned`, `refused`), `reason`, `products` of `id` and `revisionId` for an approval. 204. |
| `GET /admin/brands/{brandId}/campaigns/{id}/image`, `/products/{productId}/cover` | The pictures of the preview |

- `problems` lists what keeps a waiting request from being approved now: `product_not_shown` with its product, `image_not_shown`, `brand_not_shown`, `first_day_passed`. After a refused approval the portal reads the request again and shows them.
- A product or image that cannot be shown now has no picture. Titles then come from `FindTitleAsync`.

| Code | Status | When |
| --- | --- | --- |
| `campaign_unknown` | 404 | Also for another brand |
| `campaign_changed` | 409 | Another version of the request or of a product |
| `campaign_state_invalid` | 409 | The state does not allow it, or the campaign has started |
| `campaign_limit` | 409 | The brand already has 3 that count |
| `campaign_not_showable` | 409 | A product, the image or the brand cannot be shown now, or the first day has come |
| `campaign_incomplete` | 409 | Sent before it is complete |
| `campaign_draft_limit` | 409 | 10 drafts exist |
| `campaign_type_invalid`, `campaign_products_invalid`, `campaign_image_invalid`, `campaign_text_invalid`, `campaign_days_invalid`, `campaign_period_invalid`, `decision_invalid`, `reason_invalid` | 400 | With the field |

Sending can also fail with the 400 codes for days that have become too early.

### 5.6 Audit, events and email

| Audit action | Target and content |
| --- | --- |
| `campaign.sent`, `campaign.taken_back`, `campaign.cancelled` | The campaign, scope brand, status before and after |
| `campaign.decided` | As above, with the reason of a return or refusal in `Reason` |

Content, such as the spotlight text, never goes into audit records or logs. Saving a draft is not audited.

| Event, in `BrandEvents.cs` | Raised | Effect in Notification |
| --- | --- | --- |
| `campaigns.campaign_submitted.v1` | Each time a request is sent | `ReviewNoticeHandler`: notice and email to operators, new template `campaign_submitted`, activity `campaigns` |
| `campaigns.campaign_decided.v1` | Each decision | `ReviewDecidedHandler`: new owner text `campaign_result`, which names neither brand nor result |

`NoticeResponse` gains `activity`, so that the admin portal links such a notice to `/campaigns`. Notification needs no migration.

### 5.7 Preview

- Move from the storefront app to `@origin/storefront-view`: `Pack`, `Sponsored`, the launch scene of one day, the featured plate and the spotlight, with their styles from `campaigns.css`. They take plain data and picture addresses, and know nothing of the API.
- The launch scene gains an optional label สปอนเซอร์. The spotlight takes its image as data instead of the fixed tea photo.
- The storefront app uses the moved parts with the made-up campaigns, and must look exactly as before. `LaunchWeek` keeps the seven days, `SeasonalCollection` stays where it is.
- Both portals show the preview in their existing `storefront-frame.html`, at desktop and phone width. The owner sees it beside the form, and the operator on the request page.

### 5.8 Portals

Follow `DESIGN.md` "Back office". All copy is Thai, and every state is a word.

```text
Brand, owner only: menu "แคมเปญ"
  List    table: type, products, days, state        [ขอแคมเปญใหม่]
  Request form                        | preview
          type (only when new)        |   as on the home page
          products · image · text     |   desktop / phone
          period 7/14 · start day     |
          "มี N แคมเปญสลับแสดงในช่วงนี้"
          "ไม่รับประกันจำนวนครั้งที่แสดง"
          [บันทึก] [ส่งให้ตรวจสอบ]
  Read    state, days, earlier reasons, preview      [นำกลับมาแก้] [ยกเลิกแคมเปญ]

Admin: menu "แคมเปญ" in "จัดการ"
  List    waiting | approved: brand, type, days, sent
  Page    facts, sharing, problems, reasons  | preview
          form: approve / return / refuse, with a reason
```

- Dialogs ask before taking back an approved campaign (`แคมเปญจะไม่ได้รับอนุมัติแล้ว และต้องส่งให้ตรวจสอบใหม่`), before cancelling and before deleting.
- Nothing in the portal promises views, clicks or sales, or names a price.
- While `isOpen` is false, the owner's page says that campaigns are not open and keeps the list readable.
- Cover loading, error, lost access and conflict. Typed values stay after a refusal. Everything works by keyboard and at 390 px.
- Add Thai labels for the new audit actions and activity.

### 5.9 What later slices rely on

- R2-FS02 shows a campaign only if it is `approved`, today is one of its days, the gate allows `campaigns` for the brand, §5.3 still holds, and each product still has the approved `revision_id`. It picks by turns as in §3, on the server and for each request, and adds stopping by an operator.
- R2-FS02 also updates the periods on `/for-brands`, which now say that days are agreed later.
- R2-FS03 reuses requests, decisions and the limit, and brings its own number of products for each season.

## 6. Security and limits

- Only the server sets states and the approved versions.
- The sharing numbers never name a brand, and another brand's request looks unknown.
- Preview pictures come through routes that check the caller, are never cached, and name no storage address.
- The spotlight text is plain text. An operator reads it before it can appear.
- No new login, queue, worker or scheduler is added. No job ends a campaign, because the date decides.

## 7. Implementation Chunk Plan

One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | Module, activity, permission, settings, migration; `IPublicStorefronts` images; owner's drafts, options, sending, limit; audit; `campaign_submitted` notice; API types | §§3, 5.1 to 5.6; `ContentModule.cs`, `PublicStorefronts.cs`, `PublishedProducts.cs`, `Activity.cs`, `Rules.cs`, `ReviewNoticeHandler.cs`, `Listings.cs` | — | TF-25-TC01 to TC03; US-064 through the API | U; I for Campaigns, Content, Notification and Operations, with `Smoke` for the migration; architecture tests; `api:check`, `api:compat` | An owner can prepare and send a request, and every refusal has its code |
| C02 | Operator list, request, pictures, sharing and decisions; taking back and cancelling; `campaign_decided` email; API types | §§3 Sharing, Deciding, Taking back, 4, 5.4 to 5.6; C01's `Campaign.cs`, `DecideListing.cs`, `ListListings.cs`, `ReviewDecidedHandler.cs`, `LiveOfferTests.cs` (two changes at once) | C01 | TF-25-TC04; US-065, US-066 through the API | U; I for Campaigns and Notification, with `Crash`; `api:check`, `api:compat` | Every request can be decided, taken back and cancelled, and only one of two decisions counts |
| C03 | Shared campaign views and styles; the storefront uses them | §5.7; `campaigns.css`, `LaunchWeek.tsx`, `FeaturedProducts.tsx`, `BrandSpotlight.tsx`, `ForBrandsPage.tsx`, `storefront-view/src/index.ts` | — | Preview part of US-065-AC01 | Existing Vitest, lint, format, types and build of all three apps; M1 | The home page and `/for-brands` look as before |
| C04 | Brand portal: list, form, preview, take back, cancel | §5.8; `StorefrontFrame.tsx`, `ChannelsPage.tsx`, `ChannelForm.tsx`, `AppLayout.tsx`, `fake-api.ts` | C02, C03 | Screens for US-064 and US-066 | Portal tests in §8; lint, format, types, build | An owner finishes every task, including each refusal |
| C05 | Admin portal: list, page, preview, decision, notice link, labels; README, `docs/core-rules.md`, `DESIGN.md`; final check | §5.8; `ListingPage.tsx`, `ListingsPage.tsx`, `DecisionForm.tsx`, `ReviewForm.tsx`, `StorefrontPage.tsx` (`Frame`), `NoticesPage.tsx` | C04 | Screens for US-065; recheck all | Portal tests in §8; M2; `node tools/verify.mjs` | Every criterion passes together |

C03 can run before or beside C01 and C02. Integration checkpoints follow C02 (the whole API) and C05 (everything).

In C05, `docs/core-rules.md` gets: campaigns reserve nothing and share places by turns, approval is tied to the exact product version, approval and sending ask `campaigns`, and whoever shows a campaign checks §5.9 on every request. The project context names the module.

## 8. Verification and decisions

Confirmed test seams, all existing:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain types and validators, `tests/Modules.UnitTests/Campaigns` | Days at the edge of midnight in Bangkok, periods, transitions, what counts towards the limit | Anything that needs the database |
| I: HTTP API with PostgreSQL, `tests/WebApi.IntegrationTests/Campaigns` | Access, checks across modules, races, audit, events | Page behavior, mail delivery |
| Portal: the whole `<App />` with `fake-api.ts`, `Campaigns.test.tsx` in both portals | The owner sends and is refused, takes back after the warning; the operator sees a problem and the sharing number, and decides | Layout and the look of the preview |

| Criteria | Check |
| --- | --- |
| TF-25-TC01 | Architecture tests |
| TF-25-TC02 | I: off, approved, paused for one brand |
| TF-25-TC03, TC04 | I: several requests sent at once, and two decisions at once, repeated several times |
| US-064-AC01, AC02, AC04, AC06 | I |
| US-064-AC03, AC05 | U for dates and what counts, I for the limit |
| US-065-AC01 | I for the order and facts, M2 for the look |
| US-065-AC02 to AC06 | I. Portal test for AC04 and AC06. |
| US-066-AC01 to AC04 | U for transitions, I for the limit afterwards. Portal test for the warning. |

| Manual check | Steps |
| --- | --- |
| M1 in C03 | Compare `/` and `/for-brands` with `main` at 390 px and desktop, for each taste, with reduced motion and without JavaScript |
| M2 in C05 | With AppHost, at both widths, by mouse and keyboard: send each type, approve, return and refuse, take back, cancel, hide a product while a request waits, pause campaigns, and read the notice and both emails in Mailpit |

Commands are in the README.

### Decisions

Decided by the project developer on 2027-01-01:

1. Campaigns reserve nothing and share each place by random turns: a brand first, then one of its campaigns. This replaces reserved days.
2. There is no limit for each month. A brand has at most 3 campaigns that wait or are approved and not over.
3. The owner chooses 7 or 14 days for Featured Product and Brand Spotlight. Product Launch stays at 7. A price by category and period may follow in a later release.
4. Changing a waiting or approved request starts by taking it back.
5. A campaign ends at most 60 days ahead.
6. Owner and operator see how many campaigns share the days, and nobody is promised how often one is shown.
7. The preview uses the same parts as the home page, moved to a shared package.
8. New tests use the three seams above.

9. A returned or taken back request does not count towards the 3, and sending it again checks the limit.
10. A new version of a product between looking and approving refuses the approval.
11. Which actions stop while campaigns are off.
12. Operators get a notice and email for each sent request.
13. A spotlight text of 20 to 200 characters, without the logo as image, and at most 10 drafts.

The project developer approved the draft on 2027-01-01: the business rules in §3 as business owner or with the Founder's agreement, and the technical criteria, design, chunks C01 to C05, verification and changed story texts as technical owner. This covers synthetic data only.

### Risks

- The brand can rename or redesign its storefront after approval. Only the text, image, products and their versions are fixed.
- The more campaigns share a place, the less each is shown. With few visitors, turns can be uneven by chance. Watch the numbers in the pilot (VAL-61), and decide on a limit before anything is sold.
- Reserving days later, for example for paid campaigns, needs new storage and the evidence of CSP-CAM.
- Returned and taken back requests are not limited in number, beyond what operators must read first.
- The moved styles are checked by eye only.
- This slice authorizes no real activity. Gate L3-M, VAL-60 and VAL-61 stay open. BRD 1.3 and TDD 1.3 are not formally signed off, and approval here accepts them as the baseline for this slice only.
